using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace IllusionGame.UI
{
    public sealed class PanelStackController : MonoBehaviour
    {
        private readonly List<GameObject> stack = new();

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                CloseTop();
        }

        public void Open(GameObject panel)
        {
            if (panel == null)
                return;

            stack.Remove(panel);
            stack.Add(panel);
            panel.SetActive(true);
        }

        public void Close(GameObject panel)
        {
            if (panel == null)
                return;

            stack.Remove(panel);
            panel.SetActive(false);
        }

        public void CloseTop()
        {
            while (stack.Count > 0)
            {
                var index = stack.Count - 1;
                var panel = stack[index];
                stack.RemoveAt(index);
                if (panel == null || !panel.activeSelf)
                    continue;

                panel.SetActive(false);
                return;
            }
        }
    }
}
