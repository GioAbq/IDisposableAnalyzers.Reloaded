namespace ValidCode;

public class WithMultidimensional
{
    public WithMultidimensional()
    {
        Data2D = new int[3, 3];
        for (var i = 0; i < 3; ++i)
        {
            for (var j = 0; j < 3; ++j)
            {
                Data2D[i, j] = i * j;
            }
        }
    }

    public int[,] Data2D { get; set; }
}