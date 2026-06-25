namespace ValidCode.Rx;

using System.ComponentModel;
using System.Runtime.CompilerServices;

public class NotifyPropertyChanged : INotifyPropertyChanged
{
    private int value;

    public event PropertyChangedEventHandler? PropertyChanged;

    public int Value
    {
        get => value;
        set
        {
            if (value == this.value)
            {
                return;
            }

            this.value = value;
            OnPropertyChanged();
        }
    }

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
