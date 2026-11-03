using UnityEngine;

namespace YuewangTower.Input
{
    /// <summary>
    /// 鼠标光标的唯一入口：系统 UI 模式（对话/展品/画笔等）与 LeftAlt 长按模式
    /// 合并后成对设置锁定状态与可见性。
    /// </summary>
    public static class CursorController
    {
        private static bool systemUIMode;
        private static bool holdUIMode;

        public static bool IsUIMode => systemUIMode || holdUIMode;

        public static void SetUIMode(bool uiMode)
        {
            systemUIMode = uiMode;
            Apply();
        }

        public static void SetHoldMode(bool held)
        {
            if (holdUIMode == held)
                return;

            holdUIMode = held;
            Apply();
        }

        private static void Apply()
        {
            bool uiMode = IsUIMode;
            Cursor.lockState = uiMode ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = uiMode;
        }
    }
}
