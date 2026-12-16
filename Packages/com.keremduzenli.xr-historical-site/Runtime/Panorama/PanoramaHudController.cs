using System;
using KeremDuzenli.XrHistoricalSite.Runtime.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KeremDuzenli.XrHistoricalSite.Runtime.Panorama
{
    public sealed class PanoramaHudController : MonoBehaviour
    {
        [Header("Matrix Cell Backgrounds (Primary 1..N, Secondary 1..N)")]
        [SerializeField] private Image[] cellBackgrounds;

        [Header("Row Labels")]
        [SerializeField] private TMP_Text primaryRowLabel;
        [SerializeField] private TMP_Text secondaryRowLabel;

        [Header("Status Bar Elements")]
        [SerializeField] private Image timerBadgeBackground;
        [SerializeField] private TMP_Text sceneIndicatorText;
        [SerializeField] private TMP_Text timerDisplayText;

        private static readonly Color ActiveBlueColor = new Color(0.00f, 0.40f, 0.80f, 1.00f);
        private static readonly Color InactiveCellColor = new Color(0.13f, 0.13f, 0.13f, 0.95f);
        private static readonly Color DisabledCellColor = new Color(0.13f, 0.13f, 0.13f, 0.24f);
        private static readonly Color ActiveLetterColor = Color.white;
        private static readonly Color DisabledLetterColor = new Color(1.00f, 1.00f, 1.00f, 0.24f);
        private static readonly Color EnabledRowLabelColor = new Color(0.68f, 0.68f, 0.68f, 1.00f);
        private static readonly Color DisabledRowLabelColor = new Color(0.68f, 0.68f, 0.68f, 0.28f);
        private static readonly Color ActiveTimerBadgeColor = new Color(0.00f, 0.40f, 0.80f, 1.00f);
        private static readonly Color InactiveTimerBadgeColor = new Color(0.13f, 0.13f, 0.13f, 0.55f);

        private TMP_Text[] cellLetters;

        private void Awake()
        {
            CacheCellLetters();
        }

        public void BindCellClicks(Action<int, bool> onCellSelected)
        {
            if (cellBackgrounds == null || onCellSelected == null) return;

            int halfCount = cellBackgrounds.Length / 2;
            for (int i = 0; i < cellBackgrounds.Length; i++)
            {
                if (cellBackgrounds[i] == null) continue;

                bool isSecondary = i >= halfCount;
                int viewpointIndex = isSecondary ? i - halfCount : i;
                UIButtonBinder.Bind(cellBackgrounds[i].transform, () => onCellSelected.Invoke(viewpointIndex, isSecondary));
            }
        }

        public void SetRowLabels(string primaryLabel, string secondaryLabel)
        {
            if (primaryRowLabel != null && !string.IsNullOrEmpty(primaryLabel))
            {
                primaryRowLabel.text = primaryLabel;
            }

            if (secondaryRowLabel != null && !string.IsNullOrEmpty(secondaryLabel))
            {
                secondaryRowLabel.text = secondaryLabel;
            }
        }

        public void UpdateHud(
            int activeCellIndex,
            string sceneLabel,
            bool isTimerActive,
            string timerText,
            bool isPrimaryEnabled = true,
            bool isSecondaryEnabled = true)
        {
            CacheCellLetters();

            if (cellBackgrounds != null)
            {
                int halfCount = cellBackgrounds.Length / 2;

                for (int i = 0; i < cellBackgrounds.Length; i++)
                {
                    bool isPrimaryCell = i < halfCount;
                    bool isCellEnabled = isPrimaryCell ? isPrimaryEnabled : isSecondaryEnabled;

                    if (cellBackgrounds[i] != null)
                    {
                        cellBackgrounds[i].color = !isCellEnabled
                            ? DisabledCellColor
                            : (i == activeCellIndex ? ActiveBlueColor : InactiveCellColor);
                    }

                    if (cellLetters != null && i < cellLetters.Length && cellLetters[i] != null)
                    {
                        cellLetters[i].color = isCellEnabled ? ActiveLetterColor : DisabledLetterColor;
                    }
                }
            }

            if (primaryRowLabel != null)
            {
                primaryRowLabel.color = isPrimaryEnabled ? EnabledRowLabelColor : DisabledRowLabelColor;
            }

            if (secondaryRowLabel != null)
            {
                secondaryRowLabel.color = isSecondaryEnabled ? EnabledRowLabelColor : DisabledRowLabelColor;
            }

            if (timerBadgeBackground != null)
            {
                timerBadgeBackground.color = isTimerActive ? ActiveTimerBadgeColor : InactiveTimerBadgeColor;
            }

            if (sceneIndicatorText != null)
            {
                sceneIndicatorText.text = sceneLabel;
            }

            if (timerDisplayText != null)
            {
                timerDisplayText.text = timerText;
            }
        }

        private void CacheCellLetters()
        {
            if (cellBackgrounds == null) return;
            if (cellLetters != null && cellLetters.Length == cellBackgrounds.Length) return;

            cellLetters = new TMP_Text[cellBackgrounds.Length];
            for (int i = 0; i < cellBackgrounds.Length; i++)
            {
                if (cellBackgrounds[i] != null)
                {
                    cellLetters[i] = cellBackgrounds[i].GetComponentInChildren<TMP_Text>(true);
                }
            }
        }
    }
}
