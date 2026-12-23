using MuseumCompanion.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MuseumCompanion.UI
{
    /// <summary>Gắn lên Button để chuyển scene (MainMenu / ARScan / Collection) mà không cần nối sự kiện tay.</summary>
    [RequireComponent(typeof(Button))]
    public class SceneButton : MonoBehaviour
    {
        public enum Target { MainMenu, ARScan, Collection }
        public Target target;

        void Awake()
        {
            GetComponent<Button>().onClick.AddListener(() =>
            {
                switch (target)
                {
                    case Target.MainMenu: SceneFlow.GoToMainMenu(); break;
                    case Target.ARScan: SceneFlow.GoToScan(); break;
                    default: SceneFlow.GoToCollection(); break;
                }
            });
        }
    }
}
