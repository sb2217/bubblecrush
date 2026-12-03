using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class SpaceMatchTile : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    private SpaceMatchGame game;
    private Image background;
    private Image character;
    private RectTransform rect;
    private Vector2 pressPosition;
    private int pointerId = -1;
    private int x;
    private int y;

    public BoardCell Cell => new BoardCell(x, y);
    public RectTransform Rect => rect;
    public Image Character => character;

    public void Initialise(SpaceMatchGame owner, int column, int row, Sprite tileSprite)
    {
        game = owner;
        x = column;
        y = row;
        rect = GetComponent<RectTransform>();
        background = GetComponent<Image>();
        background.sprite = tileSprite;
        character = transform.GetChild(0).GetComponent<Image>();
    }

    public void SetPiece(Sprite piece)
    {
        character.sprite = piece;
        character.color = Color.white;
        character.rectTransform.anchoredPosition = Vector2.zero;
        transform.localScale = Vector3.one;
    }

    public void MoveTo(BoardCell cell)
    {
        x = cell.X;
        y = cell.Y;
    }

    public void SetSelected(bool selected)
    {
        background.sprite = selected ? game.SelectedTileSprite : game.TileSprite;
        if (selected)
        {
            StopAllCoroutines();
            StartCoroutine(Bounce());
        }
    }

    private IEnumerator Bounce()
    {
        float time = 0f;
        while (time < 0.18f)
        {
            time += Time.unscaledDeltaTime;
            float scale = 1f + Mathf.Sin(time / 0.18f * Mathf.PI) * 0.12f;
            transform.localScale = Vector3.one * scale;
            yield return null;
        }
        transform.localScale = Vector3.one;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (game.CanAcceptInput && pointerId == -1)
        {
            pointerId = eventData.pointerId;
            pressPosition = eventData.position;
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (pointerId != eventData.pointerId) return;
        pointerId = -1;
        if (!game.CanAcceptInput) return;

        Vector2 delta = eventData.position - pressPosition;
        if (delta.magnitude < 24f)
            game.SelectTile(new BoardCell(x, y));
        else if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
            game.SwipeTile(new BoardCell(x, y), delta.x > 0 ? 1 : -1, 0);
        else
            game.SwipeTile(new BoardCell(x, y), 0, delta.y > 0 ? 1 : -1);
    }
}
