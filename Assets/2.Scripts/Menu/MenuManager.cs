using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class MenuManager : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI[] menuOptions;
    [SerializeField] private TextMeshProUGUI selectionArrow;
    [SerializeField] private Color selectedColor = Color.yellow;
    [SerializeField] private Color defaultColor = Color.white;
    [SerializeField] private string gameSceneName = GameSceneNames.Gameplay;

    private int currentSelection = 0;
    private RectTransform arrowRect;
    private Vector2[] menuPositions; 
    private bool isReady;

    private void Start()
    {
        if (selectionArrow == null || menuOptions == null || menuOptions.Length == 0)
        {
            Debug.LogError("[MenuManager] menuOptions와 selectionArrow를 인스펙터에 설정해야 합니다.");
            return;
        }

        arrowRect = selectionArrow.GetComponent<RectTransform>();
        menuPositions = new Vector2[menuOptions.Length];
        for (int i = 0; i < menuOptions.Length; i++)
        {
            if (menuOptions[i] == null)
            {
                Debug.LogError($"[MenuManager] menuOptions[{i}]가 비어 있습니다.", this);
                return;
            }

            menuPositions[i] = menuOptions[i].GetComponent<RectTransform>().localPosition;
        }

        isReady = true;
        UpdateSelectionUI();
    }

    private void Update()
    {
        if (!isReady) return;

        if (Input.GetKeyDown(KeyCode.UpArrow))
        {
            currentSelection = CyclicSelection.Move(currentSelection, -1, menuOptions.Length);
            UpdateSelectionUI();
        }
        else if (Input.GetKeyDown(KeyCode.DownArrow))
        {
            currentSelection = CyclicSelection.Move(currentSelection, 1, menuOptions.Length);
            UpdateSelectionUI();
        }
        else if (Input.GetKeyDown(KeyCode.Z))
        {
            OnSelect();
        }
    }

    private void OnSelect()
    {
        switch (currentSelection)
        {
            case 0:
                SceneManager.LoadScene(gameSceneName);
                break;
            case 1:
                Application.Quit();
                break;
        }
    }

    private void UpdateSelectionUI()
    {
        for (int i = 0; i < menuOptions.Length; i++)
        {
            RectTransform rect = menuOptions[i].GetComponent<RectTransform>();
            rect.localPosition = menuPositions[i];
            menuOptions[i].color = (i == currentSelection) ? selectedColor : defaultColor;
            menuOptions[i].ForceMeshUpdate();
        }

        RectTransform selectedRect = menuOptions[currentSelection].GetComponent<RectTransform>();
        Vector2 arrowPos = arrowRect.localPosition;
        arrowPos.y = selectedRect.localPosition.y;
        arrowRect.localPosition = arrowPos;

        selectionArrow.color = selectedColor;
    }
}
