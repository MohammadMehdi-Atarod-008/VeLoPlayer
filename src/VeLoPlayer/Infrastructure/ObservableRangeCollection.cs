using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace VeLoPlayer.Infrastructure;

/// <summary>Observable collection that publishes one Reset notification for bulk playlist updates.</summary>
public sealed class ObservableRangeCollection<T> : ObservableCollection<T>
{
    public void AddRange(IEnumerable<T> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        var batch = items as IList<T> ?? items.ToList();
        if (batch.Count == 0) return;

        CheckReentrancy();
        foreach (var item in batch) Items.Add(item);
        OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
        OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }
}
