using System.Text;

namespace GameKit.Core
{
    // ControlSettings はこの値を比べて変わったかを決めるので、Equals と GetHashCode を値で比べるように書く。
    public interface IGameControlSettings
    {
        void WriteJson(StringBuilder builder);
    }
}
