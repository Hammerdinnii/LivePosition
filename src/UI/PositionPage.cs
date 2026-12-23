using System;
using System.Reflection;
using BeatSaberMarkupLanguage;
using HMUI;
using LivePosition.Game;

namespace LivePosition.UI
{
    internal sealed class PositionPage : PositionControls, IDisposable
    {
        private readonly Action _moved, _opened, _closed;
        private PositionFlowCoordinator _flow;
        private PositionViewController _view;

        public PositionPage(Action moved, Action opened, Action closed)
        {
            _moved = moved;
            _opened = opened;
            _closed = closed;
        }

        protected override void Moved() => _moved();

        public void Open()
        {
            if (_flow == null)
            {
                _view = BeatSaberUI.CreateViewController<PositionViewController>();
                _view.Host = this;
                _flow = BeatSaberUI.CreateFlowCoordinator<PositionFlowCoordinator>();
                _flow.View = _view;
                _flow.Opened = _opened;
                _flow.Closed = _closed;
            }
            if (!_flow.isActivated) BeatSaberUI.MainFlowCoordinator.PresentFlowCoordinator(_flow);
        }

        public void Dispose()
        {
            if (_flow != null) UnityEngine.Object.Destroy(_flow.gameObject);
            if (_view != null) UnityEngine.Object.Destroy(_view.gameObject);
        }
    }

    internal class PositionFlowCoordinator : FlowCoordinator
    {
        public ViewController View;
        public Action Opened, Closed;

        protected override void DidActivate(bool firstActivation, bool addedToHierarchy, bool screenSystemEnabling)
        {
            if (firstActivation)
            {
                SetTitle("LivePosition");
                showBackButton = true;
                ProvideInitialViewControllers(View);
            }
            if (addedToHierarchy) Opened();
        }

        protected override void DidDeactivate(bool removedFromHierarchy, bool screenSystemDisabling)
        {
            if (removedFromHierarchy) Closed();
        }

        protected override void BackButtonWasPressed(ViewController topViewController) =>
            BeatSaberUI.MainFlowCoordinator.DismissFlowCoordinator(this);
    }

    internal class PositionViewController : ViewController
    {
        public PositionPage Host;

        protected override void DidActivate(bool firstActivation, bool addedToHierarchy, bool screenSystemEnabling)
        {
            if (firstActivation)
                GameVersion.Parser.Parse(Utilities.GetResourceContent(Assembly.GetExecutingAssembly(), "LivePosition.UI.position.bsml"), gameObject, Host);
            else
                Host.Refresh();
        }
    }
}
