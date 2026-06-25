// ReSharper disable All
namespace ValidCode.Rx;

using System;
using Gu.Reactive;

public sealed class UsingGenericSerialDisposable : IDisposable
{
    private readonly SerialDisposable<IDisposable> serial1 = new();
    private readonly SerialDisposable<IDisposable> serial2 = new();

    public void Update(IObservable<object> observable)
    {
        serial1.Disposable = observable.Subscribe(x => serial2.Disposable = Create());
    }

    private IDisposable Create() => new Disposable();

    public void Dispose()
    {
        serial1?.Dispose();
        serial2?.Dispose();
    }
}
