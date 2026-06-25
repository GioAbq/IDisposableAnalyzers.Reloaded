// ReSharper disable All
namespace ValidCode;

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using Gu.Reactive;

public sealed class UsingGuReactive : IDisposable
{
    private readonly IDisposable? disposable;
    private readonly IReadOnlyView<int>? view;
    private readonly SerialDisposable<MemoryStream> serialDisposable = new();

    public UsingGuReactive(IObservable<int> observable)
    {
        disposable = observable.Subscribe(x => serialDisposable.Disposable = new MemoryStream());
    }

    public UsingGuReactive(IObservable<IEnumerable<int>> source, Func<int, bool> filter)
    {
        view = source.AsReadOnlyView()
                          .AsReadOnlyFilteredView(filter, leaveOpen: false);
    }

    public static ReadOnlyFilteredView<T> M1<T>(IObservable<IEnumerable<T>> source, Func<T, bool> filter)
    {
        if (source is null)
        {
            throw new ArgumentNullException(nameof(source));
        }

        if (filter is null)
        {
            throw new ArgumentNullException(nameof(filter));
        }

        return source.AsReadOnlyView()
                     .AsReadOnlyFilteredView(filter, leaveOpen: false);
    }

    public static IReadOnlyView<IDisposable> M2(IObservable<IEnumerable<int>> source, Func<int, bool> filter)
    {
        if (source is null)
        {
            throw new ArgumentNullException(nameof(source));
        }

        if (filter is null)
        {
            throw new ArgumentNullException(nameof(filter));
        }

        return source.AsReadOnlyFilteredView(filter).AsMappingView(x => new Disposable(), onRemove:x => x.Dispose());
    }

    public static void M2<T>(IObservable<IEnumerable<T>> source, Func<T, bool> filter)
    {
        using var view = source.AsReadOnlyView().AsReadOnlyFilteredView(filter, leaveOpen: false);
    }

    public static void AsReadOnlyFilteredViewAsMappingView()
    {
        var source = new ObservableCollection<int>();
        using (source.AsMappingView(x => x.ToString(CultureInfo.InvariantCulture)))
        {
        }

        using (source.AsReadOnlyFilteredView(x => true)
                     .AsMappingView(x => x.ToString(CultureInfo.InvariantCulture)))
        {
        }


        var readonlyInts = new ReadOnlyObservableCollection<int>(source);
        using (readonlyInts.AsMappingView(x => x.ToString(CultureInfo.InvariantCulture)))
        {
        }

        using (readonlyInts.AsReadOnlyFilteredView(x => true)
                           .AsMappingView(x => x.ToString(CultureInfo.InvariantCulture)))
        {
        }
    }

    public void Dispose()
    {
        disposable?.Dispose();
        view?.Dispose();
        serialDisposable.Dispose();
    }
}
