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
                () => "GW2 world map shortcut", () => "Match the World Map binding in GW2. Clear to open the map yourself.");
            _centerMap = settings.DefineSetting("CenterWaypoint", true, () => "Center waypoint on Show on map",
                () => "Pan and zoom the world map. Turn off to show the marker alone.");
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
