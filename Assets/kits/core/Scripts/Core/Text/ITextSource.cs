namespace GameKit.Core
{
    public interface ITextSource
    {
        bool Contains(string key);

        string Get(string key);

        string Format(string key, params object[] args);

        string Resolve(LocalizedText text);
    }
}
