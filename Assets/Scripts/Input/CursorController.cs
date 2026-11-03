using UnityEngine;

namespace YuewangTower.Input
{
    /// <summary>鼠标光标的唯一入口：锁定状态与可见性始终成对设置。</summary>
    public static class CursorController
    {
        public static bool IsUIMode { get; private set; }

        public static void SetUIMode(bool uiMode)
        {
            IsUIMode = uiMode;
            Cursor.lockState = uiMode ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = uiMode;
        }

        public static void Toggle()
        {
            SetUIMode(Cursor.lockState == CursorLockMode.Locked || !Cursor.visible);
        }
    }
}
