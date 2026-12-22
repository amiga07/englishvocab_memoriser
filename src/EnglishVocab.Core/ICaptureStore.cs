namespace EnglishVocab.Core;

public interface ICaptureStore
{
    Task<bool> SaveIfNewAsync(Capture capture, CancellationToken cancellationToken);
    Task<int> CountAsync(Guid userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Capture>> GetRecentAsync(Guid userId, int take, CancellationToken cancellationToken);
}
