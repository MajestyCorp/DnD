using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DnD.UI
{
    public sealed class CustomAvatarGroup : MonoBehaviour
    {
        [SerializeField] private CustomAvatarItem itemTemplate;
        [SerializeField] private Button editButton;
        [SerializeField] private Button doneButton;
        [SerializeField] private Button addButton;

        private readonly List<CustomAvatarItem> tiles = new();
        private readonly Vector3[] corners = new Vector3[4];
        private bool editing;

        public void Build(ImageLibrary library, GridLayoutGroup layout, Action add, Action<string> select, Action<string> delete,
            bool startEditing = false)
        {
            var ids = library.ListIds();
            var grid = GetComponent<GridLayoutGroup>();
            grid.cellSize = layout.cellSize;
            grid.spacing = layout.spacing;
            grid.constraint = layout.constraint;
            grid.constraintCount = layout.constraintCount;
            editButton.onClick.AddListener(ToggleEditing);
            doneButton.onClick.AddListener(ToggleEditing);
            addButton.onClick.AddListener(() =>
            {
                SoundManager.Instance.PlayClick();
                add();
            });

            foreach (var id in ids)
            {
                var tile = Instantiate(itemTemplate, itemTemplate.transform.parent);
                tile.Bind(library, id, () =>
                {
                    if (editing) delete(id);
                    else select(id);
                });
                tiles.Add(tile);
            }

            SetEditing(startEditing && tiles.Count > 0);
            addButton.transform.SetAsLastSibling();
            gameObject.SetActive(true);
            if (tiles.Count > 0)
                StartCoroutine(RefreshVisible(GetComponentInParent<ScrollRect>().viewport));
        }

        // The scene uses a stencil Mask, so CanvasRenderer.cull cannot tell us which rows are offscreen.
        private IEnumerator RefreshVisible(RectTransform viewport)
        {
            yield return null;
            var wait = new WaitForSecondsRealtime(.12f);
            while (true)
            {
                int decoded = 0;
                foreach (var tile in tiles)
                {
                    var rect = (RectTransform)tile.transform;
                    rect.GetWorldCorners(corners);
                    bool visible = viewport.InverseTransformPoint(corners[1]).y >= viewport.rect.yMin
                        && viewport.InverseTransformPoint(corners[0]).y <= viewport.rect.yMax;
                    if (tile.SetVisible(visible) && ++decoded == 2)
                    {
                        decoded = 0;
                        yield return null;
                    }
                }
                yield return wait;
            }
        }

        private void ToggleEditing()
        {
            SoundManager.Instance.PlayClick();
            SetEditing(!editing);
        }

        private void SetEditing(bool value)
        {
            editing = value;
            editButton.gameObject.SetActive(!editing && tiles.Count > 0);
            doneButton.gameObject.SetActive(editing);
            foreach (var tile in tiles) tile.SetEditing(editing);
            addButton.gameObject.SetActive(!editing);
        }
    }
}
