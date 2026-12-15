using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Sonido de un botón al pasar el ratón por encima y al pulsarlo.
[RequireComponent(typeof(Button))]
public class ButtonSound : MonoBehaviour, IPointerEnterHandler
{
    void Awake() => GetComponent<Button>().onClick.AddListener(() => Sfx.Play(Sfx.Bank.uiClick));

    public void OnPointerEnter(PointerEventData eventData) => Sfx.Play(Sfx.Bank.uiHover, 0.6f);
}
