using System;

namespace Rpg.Core
{
    // 戦闘の外でパーティを整えるモード。Game.Modes に差し込み、メニューが開いている間だけ装備・道具・店・宿の操作を受ける。
    // 戦闘の途中で装備や所持品を変えられないよう、開いていないときの操作は NotOpen で断る。
    public sealed partial class MenuMode : GameKit.Core.IMode<ModeKind, Game>
    {
        private ShopSpec _pendingShop;
        private InnSpec _pendingInn;

        public MenuMode(Game game, MenuSpec spec, PartyAilments ailments = null)
        {
            Game = game ?? throw new ArgumentNullException(nameof(game));
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            Ailments = ailments ?? new PartyAilments();
        }

        public event Action FacilityChanged;

        public ModeKind Kind => ModeKind.Menu;

        public Game Game { get; }

        public MenuSpec Spec { get; }

        public PartyAilments Ailments { get; }

        public ShopSpec Shop { get; private set; }

        public InnSpec Inn { get; private set; }

        public bool IsRegistered => ReferenceEquals(Game.Modes.Find(ModeKind.Menu), this);

        public bool IsOpen => IsRegistered && Game.Modes.Current == ModeKind.Menu;

        private Content Content => Game.Content;

        public MenuOpenResult Open()
        {
            return OpenAt(null, null);
        }

        public MenuOpenResult OpenShop(string shopId)
        {
            var shop = Spec.FindShop(shopId);
            return shop == null ? MenuOpenResult.UnknownShop : OpenAt(shop, null);
        }

        public MenuOpenResult OpenInn(string innId)
        {
            var inn = Spec.FindInn(innId);
            return inn == null ? MenuOpenResult.UnknownInn : OpenAt(null, inn);
        }

        public ModeSwitchResult Close()
        {
            return Game.CloseMenu();
        }

        public void Enter(Game game)
        {
            Check(game);
            SetFacility(_pendingShop, _pendingInn);
        }

        public void Leave(Game game)
        {
            Check(game);
            SetFacility(null, null);
        }

        public void Tick(Game game, float deltaSeconds)
        {
            Check(game);
        }

        // 入るときに店や宿を決めておき、モードが切り替わったと知った側がすぐに Shop・Inn を読めるようにする。
        private MenuOpenResult OpenAt(ShopSpec shop, InnSpec inn)
        {
            if (!IsRegistered)
            {
                return MenuOpenResult.NotRegistered;
            }

            if (IsOpen)
            {
                SetFacility(shop, inn);
                return MenuOpenResult.Opened;
            }

            _pendingShop = shop;
            _pendingInn = inn;
            ModeSwitchResult result;
            try
            {
                result = Game.OpenMenu();
            }
            finally
            {
                _pendingShop = null;
                _pendingInn = null;
            }

            switch (result)
            {
                case ModeSwitchResult.Switched:
                case ModeSwitchResult.AlreadyThere:
                    return MenuOpenResult.Opened;
                case ModeSwitchResult.Busy:
                    return MenuOpenResult.Busy;
                default:
                    return MenuOpenResult.NotAllowed;
            }
        }

        private void SetFacility(ShopSpec shop, InnSpec inn)
        {
            if (ReferenceEquals(Shop, shop) && ReferenceEquals(Inn, inn))
            {
                return;
            }

            Shop = shop;
            Inn = inn;
            FacilityChanged?.Invoke();
        }

        private void Check(Game game)
        {
            if (!ReferenceEquals(game, Game))
            {
                throw new ArgumentException("this menu belongs to another game", nameof(game));
            }
        }
    }
}
