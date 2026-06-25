// ReSharper disable All
namespace ValidCode.Rx;

using System;
using System.IO;
using System.Reactive.Disposables;
using System.Reactive.Linq;

public sealed class Misc : IDisposable
{
    private readonly IDisposable subscription1;
    private readonly IDisposable? subscription2;
    private readonly SingleAssignmentDisposable singleAssignmentDisposable = new();
    private readonly CompositeDisposable compositeDisposable = new();

    public Misc(int no)
        : this(Create(no))
    {
    }

    public Misc(IObservable<object> observable)
    {
        subscription1 = observable.Subscribe(_ => { });
        subscription2 = observable?.Subscribe(_ => { });
        singleAssignmentDisposable.Disposable = observable?.Subscribe(_ => { });
    }

    public string? Text => AddAndReturnToString();
    
    public IDisposable M(bool b) => b ? Disposable.Create(() => { }) : System.Reactive.Disposables.Disposable.Empty;

    internal string? AddAndReturnToString()
    {
        return compositeDisposable.AddAndReturn(new ValidCode.Disposable())?.ToString() +
               compositeDisposable.AddAndReturn(File.OpenRead(string.Empty))?.ToString();
    }
    
    public void Dispose()
    {
        subscription1.Dispose();
        subscription2?.Dispose();
        singleAssignmentDisposable.Dispose();
        compositeDisposable.Dispose();
    }

    private static IObservable<object> Create(int i)
    {
        return Observable.Empty<object>();
    }

    public static IObservable<EventArgs> ObservableCreateCompositeDisposable()
    {
        return Observable.Create<EventArgs>(
            o =>
            {
                var tracker = new ValidCode.Disposable();
                Console.CancelKeyPress += Handler;
                return new CompositeDisposable(2)
                {
                    tracker,
                    Disposable.Create(() => Console.CancelKeyPress -= Handler),
                };

                void Handler(object? sender, EventArgs e)
                {
                    o.OnNext(e);
                }
            });
    }

    public static IObservable<EventArgs> ObservableCreateCompositeDisposable(bool b)
    {
        if (b)
        {
            return Observable.Create<EventArgs>(
                o =>
                {
                    var tracker = new ValidCode.Disposable();
                    Console.CancelKeyPress += Handler;
                    return new CompositeDisposable(2)
                    {
                        tracker,
                        Disposable.Create(() => Console.CancelKeyPress -= Handler),
                    };

                    void Handler(object? sender, EventArgs e)
                    {
                        o.OnNext(e);
                    }
                });
        }

        return Observable.Empty<EventArgs>();
    }
}
