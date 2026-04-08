using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using AetherExplorer.Core.Interfaces;
using AetherExplorer.Core.Models;
using Microsoft.Extensions.Logging;

namespace AetherExplorer.Infrastructure.Search;

/// <summary>
/// High-performance search service.
/// Uses parallel enumeration and IAsyncEnumerable to stream results to the UI as they arrive.
/// </summary>
public sealed class SearchService : ISearchService
{
    private readonly ILogger<SearchService> _log;
    private CancellationTokenSource _currentCts = new();

    public SearchService(ILogger<SearchService> log) => _log = log;

    public IAsyncEnumerable<FileItem> SearchAsync(SearchQuery query, CancellationToken ct = default)
    {
        _currentCts.Cancel();
        _currentCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        return SearchCore(query, _currentCts.Token);
    }

    public void CancelCurrentSearch() => _currentCts.Cancel();

    private async IAsyncEnumerable<FileItem> SearchCore(
        SearchQuery query,
        [EnumeratorCancellation] CancellationToken ct)
    {
        Regex? regex = null;
        if (query.UseRegex)
        {
            try { regex = new Regex(query.Pattern, RegexOptions.IgnoreCase | RegexOptions.Compiled); }
            catch (RegexParseException) { yield break; }
        }

        var options = new EnumerationOptions
        {
            IgnoreInaccessible   = true,
            RecurseSubdirectories = true,
            AttributesToSkip      = query.IncludeHidden
                ? FileAttributes.System
                : FileAttributes.Hidden | FileAttributes.System
        };

        // Use a channel to safely bridge the background enumeration to async yield
        var channel = System.Threading.Channels.Channel.CreateBounded<FileItem>(
            new System.Threading.Channels.BoundedChannelOptions(256)
            {
                FullMode = System.Threading.Channels.BoundedChannelFullMode.Wait
            });

        var writer = channel.Writer;

        // Run enumeration on background thread
        _ = Task.Run(async () =>
        {
            try
            {
                foreach (var path in Directory.EnumerateFileSystemEntries(
                    query.Root, "*", options))
                {
                    if (ct.IsCancellationRequested) break;

                    var name = Path.GetFileName(path);
                    if (!Matches(name, query.Pattern, regex)) continue;

                    bool isDir = Directory.Exists(path);
                    FileInfo? fi = isDir ? null : new FileInfo(path);

                    if (fi is not null)
                    {
                        if (query.MinSizeBytes.HasValue && fi.Length < query.MinSizeBytes) continue;
                        if (query.MaxSizeBytes.HasValue && fi.Length > query.MaxSizeBytes) continue;
                        if (query.ModifiedAfter.HasValue  && fi.LastWriteTime < query.ModifiedAfter) continue;
                        if (query.ModifiedBefore.HasValue && fi.LastWriteTime > query.ModifiedBefore) continue;
                    }

                    var item = new FileItem
                    {
                        Name         = name,
                        FullPath     = path,
                        IsDirectory  = isDir,
                        Extension    = isDir ? "" : Path.GetExtension(path).ToLowerInvariant(),
                        Size         = fi?.Length ?? 0,
                        DateModified = isDir ? Directory.GetLastWriteTime(path) : fi!.LastWriteTime,
                    };

                    await writer.WriteAsync(item, ct);
                }
            }
            catch (OperationCanceledException) { /* normal */ }
            catch (Exception ex) { _log.LogError(ex, "Search error in {Root}", query.Root); }
            finally { writer.Complete(); }
        }, ct);

        await foreach (var item in channel.Reader.ReadAllAsync(ct))
            yield return item;
    }

    private static bool Matches(string name, string pattern, Regex? regex)
    {
        if (regex is not null) return regex.IsMatch(name);
        return name.Contains(pattern, StringComparison.OrdinalIgnoreCase);
    }
}
