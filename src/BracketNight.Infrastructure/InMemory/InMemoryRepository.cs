using BracketNight.Core.Entities;
namespace BracketNight.Infrastructure.InMemory;
// Shared storage for in-memory repo
public abstract class InMemoryRepository<T> where T : class, IEntity
{
  private readonly List<T> _item = [];
  private readonly Lock _lock = new(); // the repo is a singleton, so request share it
  private int _nextId = 1;
  public Task<IReadOnlyList<T>> GetAllAsync()
  {
    lock(_lock)
    {
      return Task.FromResult<IReadOnlyList<T>>(_item.ToList());
    }
  }
  public Task<T?> GetByIdAsync(int id)
  {
    lock (_lock)
    {
      return Task.FromResult<T?>(_item.FirstOrDefault(item => item.Id == id));
    }
  }
  public Task<T> AddAsync(T item) => Task.FromResult(Add(item));
  public Task<bool> UpdateAsync(T item)
  {
    lock (_lock)
    {
      var index = _item.FindIndex(existing => existing.Id == item.Id);
      if (index == -1)
      {
        return Task.FromResult(false);
      }

      _item[index] = item;
      return Task.FromResult(true);
    }
  }

  public Task<bool> DeleteAsync(int id)
  {
        lock (_lock)
        {
            var removed = _item.RemoveAll(item => item.Id == id) > 0;
            return Task.FromResult(removed);
        }
    }

    protected T Add(T item)
    {
        lock (_lock)
        {
            item.Id = _nextId++;
            _item.Add(item);
            return item;
        }
    }
}