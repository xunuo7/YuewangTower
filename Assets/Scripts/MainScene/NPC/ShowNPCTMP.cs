using System.Collections;
using TMPro;
using UnityEngine;
//注意，项目中存在Text和TMP的打字效果组件，为了避免二义性，TMP的这个组件中变量命名可能会有点抽象
namespace MainGame.UI
{
    public class TMP_TypingEffect : MonoBehaviour
    {
        [SerializeField] private int charactersPerSecond = 30;
        private TMP_Text _tmpDialogText;
        private string _originalText;
        private Coroutine _typingCoroutine = null;  

        private void Awake()
        {
            _tmpDialogText = GetComponent<TMP_Text>();
            if (_tmpDialogText == null)
            {
                enabled = false;
                return;
            }
            _originalText = _tmpDialogText.text;
        }

        private void OnEnable()
        {
            // 每次激活时，清空并重新开始打字
            if (_typingCoroutine != null)
                StopCoroutine(_typingCoroutine);

            _tmpDialogText.text = "";
            _typingCoroutine = StartCoroutine(PlayTypingEffect(_originalText));
        }

        private void OnDisable()
        {
            // 禁用时停止协程，避免残留
            if (_typingCoroutine != null)
                StopCoroutine(_typingCoroutine);
        }

        private IEnumerator PlayTypingEffect(string content)
        {
            if (string.IsNullOrEmpty(content)) yield break;
            if (charactersPerSecond <= 0) charactersPerSecond = 30;

            float delay = 1f / charactersPerSecond;
            _tmpDialogText.text = "";

            for (int i = 0; i < content.Length; i++)
            {
                _tmpDialogText.text += content[i];
                yield return new WaitForSecondsRealtime(delay); // 忽略 timeScale
            }
            _typingCoroutine = null;
        }
    }
}