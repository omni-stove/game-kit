namespace Shooter.Runtime
{
    // ILoadoutSelect.ShowAnswer に渡す、断られた理由の文言のキー。文にするのは UI (Demo の LoadoutFormat) で、ゲーム進行は英文を画面へ渡さない。
    public static class LoadoutAnswerReasons
    {
        public const string NotConnected = "loadout.reason.notConnected";

        // サーバーの理由は英語の自由文で言語を選べないので、画面にはこのキーを出し、自由文はログ (LoadoutChoiceLog.Answer) にだけ残す。
        public const string RejectedByServer = "loadout.reason.rejectedByServer";
    }
}
