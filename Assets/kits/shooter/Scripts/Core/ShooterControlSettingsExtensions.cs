using System;
using GameKit.Core;

namespace Shooter.Core
{
    public static class ShooterControlSettingsExtensions
    {
        // シューターの形式を渡さずに読んだ設定 (Game が無い・別のゲームの値) でも動けるよう、そのときは初期値を返す。
        public static ShooterControlSettings Shooter(this ControlSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            return settings.Game as ShooterControlSettings ?? ShooterControlSettings.Default;
        }

        public static ControlSettings WithShooter(this ControlSettings settings, ShooterControlSettings shooter)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            if (shooter == null)
            {
                throw new ArgumentNullException(nameof(shooter));
            }

            return settings.WithGame(shooter);
        }

        public static ControlSettings WithShooter(this ControlSettings settings, Func<ShooterControlSettings, ShooterControlSettings> change)
        {
            if (change == null)
            {
                throw new ArgumentNullException(nameof(change));
            }

            return settings.WithShooter(change(settings.Shooter()));
        }

        public static bool IsGyroActive(this ControlSettings settings, bool aiming)
        {
            return settings.Shooter().IsGyroActive(settings, aiming);
        }
    }
}
