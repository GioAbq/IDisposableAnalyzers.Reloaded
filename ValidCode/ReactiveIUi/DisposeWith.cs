// ReSharper disable All
namespace ValidCode.ReactiveIUi;

using System;
using System.IO;
using System.Reactive.Disposables;

sealed class DisposeWith : IDisposable
{
    private readonly CompositeDisposable compositeDisposable = new();
    private readonly IDisposable disposable;

    public DisposeWith()
    {
        disposable = File.OpenRead(string.Empty).DisposeWith(compositeDisposable);
    }

    public void Dispose()
    {
        compositeDisposable.Dispose();
    }
}
