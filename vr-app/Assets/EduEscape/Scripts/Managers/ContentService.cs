using System;
using System.Linq;
using UnityEngine;

namespace EduEscape
{
    public enum LoadState { NotLoaded, Loading, Ready, Failed }

    /// <summary>Holds the educational content of the five devices as retrieved from the backend.</summary>
    public class ContentService : MonoBehaviour
    {
        private IEduEscapeApi _api;
        private ComponentDto[] _components = Array.Empty<ComponentDto>();

        public LoadState State { get; private set; }
        public string ErrorMessage { get; private set; }
        public event Action Changed;

        public void Initialize(IEduEscapeApi api) => _api = api;

        /// <summary>Loads or refreshes the content. A second call while loading is ignored.</summary>
        public void Load()
        {
            if (_api == null || State == LoadState.Loading) return;
            Set(LoadState.Loading, null);
            StartCoroutine(_api.GetComponents(result =>
            {
                if (result.Ok) _components = result.Value;
                Set(result.Ok ? LoadState.Ready : LoadState.Failed, result.Message);
            }));
        }

        public ComponentDto Find(string deviceName) =>
            _components.FirstOrDefault(c => string.Equals(c.name, deviceName, StringComparison.OrdinalIgnoreCase));

        private void Set(LoadState state, string error)
        {
            State = state;
            ErrorMessage = error;
            Changed?.Invoke();
        }
    }
}
