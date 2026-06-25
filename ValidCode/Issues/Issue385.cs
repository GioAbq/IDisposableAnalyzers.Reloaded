namespace ValidCode;

using System;
using System.Collections.ObjectModel;

using Gu.Reactive;

public sealed class Issue385 : IDisposable
{
    private readonly System.Reactive.Disposables.CompositeDisposable disposable;
    private bool disposed;

    private Issue385()
    {
        disposable = new System.Reactive.Disposables.CompositeDisposable
        {
            Xs.ObserveCollectionChangedSlim(signalInitial: false)
                   .Subscribe(_ => {}),
        };
    }

    public ObservableCollection<int> Xs { get; } = new();

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        disposable?.Dispose();
    }
}
