using System.Collections.Generic;

namespace GameKit.Core
{
    // ゲームが自分の命令 (証拠を突き付ける・戦闘を始める など) を Id で足せるよう、命令の種類をこの口で受け取る。
    public interface IStoryCommandType
    {
        string Id { get; }

        // JSON の命令に書ける項目のうち、StoryScriptJson が読む type と label を除いたもの
        IReadOnlyList<string> ItemNames { get; }

        // 誤りは ServerDataJson.Fields の断り方か、項目名を ParamName にした ArgumentException で知らせる。
        object Read(ServerDataJson.Fields fields, StoryFlagRules rules);

        // 実行の途中で止まらないよう、始める前に中身の型と飛び先とキーを確かめる。誤りは check.Fail で断る。
        void Check(StoryCommand command, StoryCommandCheck check);

        StoryStep Run(StoryCommand command, StoryScriptRunner runner);
    }
}
