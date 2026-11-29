namespace GameKit.Core
{
    public interface ITextSource
    {
        bool Contains(string key);

        string Get(string key);

        string Format(string key, params object[] args);

        // count で言語ごとの形を選び、その形の文を args で埋める。count は文に入らないので、数を出す文は args にも渡す。
        string FormatPlural(string key, PluralOperands count, params object[] args);

        string Resolve(LocalizedText text);
    }
}
