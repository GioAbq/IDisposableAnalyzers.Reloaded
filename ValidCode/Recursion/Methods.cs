// ReSharper disable All
#pragma warning disable CS0169, CS1717

namespace ValidCode.Recursion;

using System;
using System.Collections.Generic;

public class Methods
{
    private readonly IDisposable? bar1;
    private readonly IDisposable? bar2;

    public Methods()
    {
        var value = StatementBody();
        value = StatementBody(1);
        value = StatementBodyWithOptionalParameter(value);
        value = StatementBodyWithOptionalParameter(value, null);
        value = StatementBodyWithOptionalParameter(value, new[] { value });
        value = ExpressionBody();
        value = ExpressionBody(1);
        value = Cycle1();
        value = Cycle2();
        value = value;
    }

    public IDisposable StatementBody()
    {
        return StatementBody();
    }

    public IDisposable StatementBody(int value)
    {
        return StatementBody(value);
    }

    private static IDisposable StatementBodyWithOptionalParameter(IDisposable value, IEnumerable<IDisposable>? values = null)
    {
        if (values == null)
        {
            return StatementBodyWithOptionalParameter(value, new[] { value });
        }

        return value;
    }

    public Disposable ExpressionBody() => ExpressionBody();

    public IDisposable ExpressionBody(int value) => ExpressionBody(value);

    public IDisposable Cycle1() => Cycle2();

    public IDisposable Cycle2() => Cycle1();

    public void NotUsingRecursive()
    {
        var value1 = StatementBody();
        var value2 = StatementBody(1);
        var value3 = StatementBodyWithOptionalParameter(value1);
        var value4 = StatementBodyWithOptionalParameter(value1, null);
        var value5 = StatementBodyWithOptionalParameter(value1, new[] { value1 });
        var value6 = ExpressionBody();
        var value7 = ExpressionBody(1);
        var value8 = Cycle1();
        var value9 = Cycle2();
    }

    public void UsingRecursive()
    {
        using (var item = ExpressionBody())
        {
        }

        using (ExpressionBody())
        {
        }

        using (var item = Cycle1())
        {
        }

        using (Cycle1())
        {
        }
    }

    public void SameAsInCtor()
    {
        var value = StatementBody();
        value = StatementBody(1);
        value = StatementBodyWithOptionalParameter(value);
        value = StatementBodyWithOptionalParameter(value, null);
        value = StatementBodyWithOptionalParameter(value, new[] { value });
        value = ExpressionBody();
        value = ExpressionBody(1);
        value = Cycle1();
        value = Cycle2();
        value = value;
    }

    public IDisposable Return(IDisposable p, bool b)
    {
        if (b)
        {
            var temp = p;
            return p;
        }

        p = p;
        return p;
    }
}
