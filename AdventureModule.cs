using System;
using System.ComponentModel.Composition;
using Blish_HUD.Input;
using Blish_HUD.Modules;
using Blish_HUD.Settings;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace AdventureGuide
{
    [Export(typeof(Module))]
    public sealed class AdventureModule : Module
    {
        private SettingEntry<KeyBinding> _toggle, _mapKey;
        private SettingEntry<bool> _centerMap;
        private AdventureWindow _view;
        private AdventureAccount _account;

        [ImportingConstructor]
        public AdventureModule([Import("ModuleParameters")] ModuleParameters parameters) : base(parameters) { }

        protected override void DefineSettings(SettingCollection settings)
        {
            _toggle = settings.DefineSetting("Toggle",
                new KeyBinding(ModifierKeys.Ctrl | ModifierKeys.Shift, Keys.A), () => $"Toggle {Name}");
            _mapKey = settings.DefineSetting("WorldMapKey", new KeyBinding(Keys.M),
                () => "World Map Key", () => "Use your World Map key from Control Options. Clear this binding to open the map yourself.");
            _centerMap = settings.DefineSetting("CenterWaypoint", true, () => "Center Map on Waypoint",
                () => "Pan and zoom to the waypoint when you select Show on Map. Turn this off to show only the marker.");
            var local = settings.AddSubCollection("Local", renderInUi: false, lazyLoaded: false);
            local.DefineSetting("Minutes", 30); // Retain the former preference for older builds.
        }

        protected override void OnModuleLoaded(EventArgs e)
        {
            _account = new AdventureAccount(ModuleParameters.Gw2ApiManager);
            _view = new AdventureWindow(Name, ModuleParameters.ContentsManager, _toggle, _account, _mapKey, _centerMap);
            base.OnModuleLoaded(e);
        }

        protected override void Update(GameTime gameTime) => _view?.Tick();

        protected override void Unload()
        {
            _view?.Dispose();
            _view = null;
            _account?.Dispose();
            _account = null;
        }
    }
}
