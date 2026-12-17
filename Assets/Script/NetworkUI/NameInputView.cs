using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 메인메뉴 이름 입력 패널 — 저장된 이름이 없을 때만 표시하고, 화면 전체를 덮어 이름 확정 전 메뉴 조작을 막는다
public class NameInputView : MonoBehaviour
{
    [SerializeField] private TMP_InputField _nameInput;
    [SerializeField] private Button _confirmButton;
    [SerializeField] private TMP_Text _message;

    private void Awake()
    {
        _nameInput.characterLimit = PlayerNameStorage.MaxLength;
        gameObject.SetActive(PlayerNameStorage.HasName == false);
    }

    private void OnEnable()
    {
        _confirmButton.onClick.AddListener(Confirm);
        _nameInput.onSubmit.AddListener(OnSubmit);
    }

    private void OnDisable()
    {
        _confirmButton.onClick.RemoveListener(Confirm);
        _nameInput.onSubmit.RemoveListener(OnSubmit);
    }

    private void OnSubmit(string strText) => Confirm();

    private void Confirm()
    {
        if (PlayerNameStorage.TryNormalize(_nameInput.text, out string strName) == false)
        {
            _message.text = $"1~{PlayerNameStorage.MaxLength}글자 이름을 입력하세요.";
            return;
        }

        PlayerNameStorage.Save(strName);
        gameObject.SetActive(false);
    }
}
