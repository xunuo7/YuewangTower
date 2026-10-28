using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class ShowText : MonoBehaviour
{
    [SerializeField] private int letterPerSecond;//显示的速度
    private Text dialogText;
    public string dialog;

    private void Awake()
    {
        dialogText = GetComponent<Text>();
        StartCoroutine(TypeDialog(dialog));
    }


    public IEnumerator TypeDialog(string dialog)
    {
        dialogText.text = "";
        foreach (var letter in dialog.ToCharArray())
        {
            dialogText.text += letter;
            yield return new WaitForSeconds(1f / letterPerSecond);//字体显示停顿时间
        }
    }

}