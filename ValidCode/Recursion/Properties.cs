// ReSharper disable All
namespace ValidCode.Recursion;

using System;

public sealed class Properties : IDisposable
{
    private IDisposable? withBackingField1;
    private IDisposable? withBackingField2;

    public Properties()
    {
        var value = StatementBody;
        value = ExpressionBody;
        value = ExpressionBodyGetter;
        value = StatementBodyRecursiveAccessors;
        value = ExpressionBodyRecursiveAccessors;
        value = StatementBodyCycle1;
        value = StatementBodyCycle2;
        value = StatementBodyCycle3;
        value = ExpressionBodyCycle1;
        value = ExpressionBodyCycle2;
        value = ExpressionBodyCycle3;
        value = WithBackingField1;
        value = WithBackingField2;
    }

    public IDisposable StatementBody
    {
        get
        {
            return StatementBody;
        }
    }

    public IDisposable ExpressionBody => ExpressionBody;

    public IDisposable ExpressionBodyGetter
    {
        get => ExpressionBodyGetter;
    }

    public IDisposable StatementBodyRecursiveAccessors
    {
        get
        {
            return StatementBodyRecursiveAccessors;
        }

        set
        {
            if (value == StatementBodyRecursiveAccessors)
            {
                return;
            }

            StatementBodyRecursiveAccessors = value;
        }
    }

    public IDisposable ExpressionBodyRecursiveAccessors
    {
        get
        {
            return ExpressionBodyRecursiveAccessors;
        }

        set
        {
            if (value == ExpressionBodyRecursiveAccessors)
            {
                return;
            }

            ExpressionBodyRecursiveAccessors = value;
        }
    }

    public IDisposable StatementBodyCycle1
    {
        get
        {
            return StatementBodyCycle2;
        }

        set
        {
            if (value == StatementBodyCycle2)
            {
                return;
            }

            StatementBodyCycle2 = value;
        }
    }

    public IDisposable StatementBodyCycle2
    {
        get => StatementBodyCycle3;
        set
        {
            if (value == StatementBodyCycle3)
            {
                return;
            }

            StatementBodyCycle3 = value;
        }
    }

    public IDisposable StatementBodyCycle3
    {
        get => StatementBodyCycle1;
        set
        {
            if (value == StatementBodyCycle1)
            {
                return;
            }

            StatementBodyCycle1 = value;
        }
    }

    public IDisposable ExpressionBodyCycle1 => ExpressionBodyCycle2;

    public IDisposable ExpressionBodyCycle2 => ExpressionBodyCycle3;

    public IDisposable ExpressionBodyCycle3 => ExpressionBodyCycle1;

    public IDisposable? WithBackingField1
    {
        get
        {
            return withBackingField1;
        }

        set
        {
            if (Equals(value, withBackingField1))
            {
                return;
            }

            if (value != null && withBackingField2 != null)
            {
                WithBackingField2 = null;
            }

            withBackingField1 = value;
        }
    }

    public IDisposable? WithBackingField2
    {
        get
        {
            return withBackingField2;
        }

        set
        {
            if (Equals(value, withBackingField2))
            {
                return;
            }

            if (value != null && withBackingField1 != null)
            {
                WithBackingField1 = null;
            }

            withBackingField2 = value;
        }
    }

    public void Dispose()
    {
#pragma warning disable IDISP007 // Don't dispose injected
        withBackingField1?.Dispose();
        withBackingField2?.Dispose();
        StatementBody.Dispose();
        ExpressionBody.Dispose();
        ExpressionBodyGetter.Dispose();
        StatementBodyRecursiveAccessors.Dispose();
        ExpressionBodyRecursiveAccessors.Dispose();
        StatementBodyCycle1.Dispose();
        StatementBodyCycle2.Dispose();
        StatementBodyCycle3.Dispose();
        ExpressionBodyCycle1.Dispose();
        ExpressionBodyCycle2.Dispose();
        ExpressionBodyCycle3.Dispose();
        WithBackingField1?.Dispose();
        WithBackingField2?.Dispose();
#pragma warning restore IDISP007 // Don't dispose injected
    }

    public void SameAsInCtor()
    {
        var value = StatementBody;
        value = ExpressionBody;
        value = ExpressionBodyGetter;
        value = StatementBodyRecursiveAccessors;
        value = ExpressionBodyRecursiveAccessors;
        value = StatementBodyCycle1;
        value = StatementBodyCycle2;
        value = StatementBodyCycle3;
        value = ExpressionBodyCycle1;
        value = ExpressionBodyCycle2;
        value = ExpressionBodyCycle3;
        value = WithBackingField1;
        value = WithBackingField2;
    }

    public void UsingRecursive()
    {
        using (var item = StatementBody)
        {
        }

        using (StatementBody)
        {
        }

        using (var item = ExpressionBody)
        {
        }

        using (ExpressionBody)
        {
        }

        using (var item = ExpressionBodyGetter)
        {
        }

        using (ExpressionBodyGetter)
        {
        }

#pragma warning disable IDISP007 // Don't dispose injected
        using (var item = StatementBodyRecursiveAccessors)
        {
        }

        using (StatementBodyRecursiveAccessors)
        {
        }

        using (var item = ExpressionBodyRecursiveAccessors)
        {
        }

        using (ExpressionBodyRecursiveAccessors)
        {
        }

        using (var item = StatementBodyCycle1)
        {
        }

        using (StatementBodyCycle1)
        {
        }

        using (var item = ExpressionBodyCycle1)
        {
        }

        using (ExpressionBodyCycle1)
        {
        }

        using (var item = WithBackingField1)
        {
        }

        using (WithBackingField1)
        {
        }

        using (var item = withBackingField1)
        {
        }

        using (withBackingField1)
        {
        }

        using (var item = WithBackingField2)
        {
        }

        using (WithBackingField2)
        {
        }

        using (var item = withBackingField2)
        {
        }

        using (withBackingField2)
        {
        }
#pragma warning restore IDISP007 // Don't dispose injected
    }
}
