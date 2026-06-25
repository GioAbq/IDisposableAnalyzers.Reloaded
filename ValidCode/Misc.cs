// ReSharper disable All
namespace ValidCode;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Reactive.Disposables;

public sealed class Misc : IDisposable
{
#pragma warning disable CS0169
    private static readonly PropertyChangedEventArgs IsDirtyPropertyChangedEventArgs = new(nameof(IsDirty));
    private readonly SingleAssignmentDisposable subscription = new();
    private readonly CompositeDisposable compositeDisposable = new();
    private readonly Lazy<IDisposable> lazyDisposable;

    private readonly IDisposable? meh1;
    private readonly IDisposable? meh2;
    private readonly IDisposable disposable;
    private bool isDirty;

    public Misc(IDisposable disposable)
    {
        subscription.Disposable = File.OpenRead(string.Empty);
        this.disposable = Bar(disposable);
        using (var temp = CreateDisposableProperty)
        {
        }

        using (var temp = CreateDisposable())
        {
        }

        lazyDisposable = new Lazy<IDisposable>(() =>
        {
            var temp = new Disposable();
            return temp;
        });
    }

    public event PropertyChangedEventHandler? PropertyChanged
    {
        add { PropertyChangedCore += value; }
        remove { PropertyChangedCore -= value; }
    }

    private event PropertyChangedEventHandler? PropertyChangedCore;

    public IDisposable? Disposable => subscription.Disposable;

#pragma warning disable IDISP012 // Property should not return created disposable
    public IDisposable CreateDisposableProperty => new Disposable();
#pragma warning restore IDISP012 // Property should not return created disposable

    public bool IsDirty
    {
        get
        {
            return isDirty;
        }

        private set
        {
            if (value == isDirty)
            {
                return;
            }

            isDirty = value;
            PropertyChangedCore?.Invoke(this, IsDirtyPropertyChangedEventArgs);
        }
    }

    public static IDisposable? AssignLocalInSwitch(int i)
    {
        IDisposable? result;
        if (i == 0)
        {
            result = null;
        }
        else
        {
            switch (i)
            {
                case 1:
                    result = File.OpenRead(string.Empty);
                    break;
                case 2:
                    result = File.OpenRead(string.Empty);
                    break;
                default:
                    result = null;
                    break;
            }
        }

        return result;
    }

    public void Dispose()
    {
        subscription.Dispose();
        compositeDisposable.Dispose();
        if (lazyDisposable.IsValueCreated)
        {
            lazyDisposable.Value.Dispose();
        }
    }

    public IDisposable CreateDisposable() => new Disposable();

    public static void Touch(string fileName)
    {
        File.Create(fileName).Dispose();
        File.Create(fileName)?.Dispose();
    }

    private static IDisposable Bar(IDisposable disposable, IEnumerable<IDisposable>? disposables = null)
    {
        if (disposables == null)
        {
            return Bar(disposable, new[] { disposable });
        }

        return disposable;
    }
}
