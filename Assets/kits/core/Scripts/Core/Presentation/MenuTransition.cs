using System;

namespace GameKit.Core
{
    public sealed class MenuTransition
    {
        private MenuTransition(MenuTransitionKind kind, string scenePath, string sceneId, bool startsTutorial)
        {
            Kind = kind;
            ScenePath = scenePath;
            SceneId = sceneId;
            StartsTutorial = startsTutorial;
        }

        public MenuTransitionKind Kind { get; }

        // Load で作ったときだけ入り、Switch で作ったときは null。
        public string ScenePath { get; }

        // Switch で作ったときだけ入り、Load で作ったときは null。
        public string SceneId { get; }

        public bool StartsTutorial { get; }

        public static MenuTransition Quit { get; } = new MenuTransition(MenuTransitionKind.Quit, null, null, false);

        public static MenuTransition Load(string scenePath, bool startsTutorial = false)
        {
            if (string.IsNullOrWhiteSpace(scenePath))
            {
                throw new ArgumentException("scene path must not be empty", nameof(scenePath));
            }

            return new MenuTransition(MenuTransitionKind.LoadScene, scenePath, null, startsTutorial);
        }

        // シーンの Id (SceneTransitionSpec の表の Id) で行き先を持つ。パスはゲームのデータが決めるので、メニューの経路にはパスを書かない。
        public static MenuTransition Switch(string sceneId, bool startsTutorial = false)
        {
            return new MenuTransition(MenuTransitionKind.LoadScene, null, SpecLists.Id(sceneId, nameof(sceneId)), startsTutorial);
        }

        public override string ToString()
        {
            if (Kind == MenuTransitionKind.Quit)
            {
                return "quit";
            }

            var text = SceneId != null ? "switch to " + SceneId : "load " + ScenePath;
            return StartsTutorial ? text + " tutorial" : text;
        }
    }
}
