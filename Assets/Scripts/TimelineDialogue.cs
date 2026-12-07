using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class TimelineDialogue : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI[] dialogueLines;
    [SerializeField, Tooltip("Gán MP3 theo thứ tự Cau1, Cau2, Cau3...")]
    private AudioClip[] dialogueVoiceClips;
    [SerializeField] private bool showSubtitles;
    [SerializeField, Min(0f)] private float characterDelay = 0.04f;

    private AudioSource voiceSource;
    private bool[] lineWasActive;
    private bool[] missingVoiceWarningLogged;
    private Coroutine[] typingCoroutines;

    private void Awake()
    {
        voiceSource = GetComponent<AudioSource>();
        voiceSource.playOnAwake = false;
        voiceSource.loop = false;
        voiceSource.spatialBlend = 0f;
        voiceSource.Stop();

        if (dialogueLines == null || dialogueLines.Length == 0)
        {
            TextMeshProUGUI[] sceneTexts = Resources.FindObjectsOfTypeAll<TextMeshProUGUI>();
            List<TextMeshProUGUI> detectedLines = new List<TextMeshProUGUI>();

            foreach (TextMeshProUGUI sceneText in sceneTexts)
            {
                if (sceneText.gameObject.scene == gameObject.scene
                    && sceneText.gameObject.name.StartsWith("Cau", StringComparison.OrdinalIgnoreCase))
                {
                    detectedLines.Add(sceneText);
                }
            }

            detectedLines.Sort(CompareLineOrder);
            dialogueLines = detectedLines.ToArray();
        }

        if (dialogueLines.Length == 0)
        {
            Debug.LogWarning("TimelineDialogue không tìm thấy TextMeshPro có tên bắt đầu bằng 'Cau'.", this);
        }

        foreach (TextMeshProUGUI line in dialogueLines)
        {
            if (line != null)
            {
                line.enabled = showSubtitles;
            }
        }

        lineWasActive = new bool[dialogueLines.Length];
        missingVoiceWarningLogged = new bool[dialogueLines.Length];
        typingCoroutines = new Coroutine[dialogueLines.Length];
    }

    private void Update()
    {
        for (int i = 0; i < dialogueLines.Length; i++)
        {
            TextMeshProUGUI line = dialogueLines[i];
            if (line == null)
            {
                continue;
            }

            bool isActive = line.gameObject.activeInHierarchy;
            if (isActive && !lineWasActive[i])
            {
                PlayVoiceClip(i, line);
                if (showSubtitles)
                {
                    typingCoroutines[i] = StartCoroutine(TypeLine(line, i));
                }
            }
            else if (!isActive && lineWasActive[i] && typingCoroutines[i] != null)
            {
                StopCoroutine(typingCoroutines[i]);
                typingCoroutines[i] = null;
            }

            lineWasActive[i] = isActive;
        }
    }

    private static int CompareLineOrder(TextMeshProUGUI left, TextMeshProUGUI right)
    {
        int leftNumber = GetLineNumber(left.gameObject.name);
        int rightNumber = GetLineNumber(right.gameObject.name);
        int numberComparison = leftNumber.CompareTo(rightNumber);

        return numberComparison != 0
            ? numberComparison
            : string.Compare(left.gameObject.name, right.gameObject.name, StringComparison.OrdinalIgnoreCase);
    }

    private static int GetLineNumber(string lineName)
    {
        int suffixStart = lineName.Length;
        while (suffixStart > 0 && char.IsDigit(lineName[suffixStart - 1]))
        {
            suffixStart--;
        }

        return int.TryParse(lineName.Substring(suffixStart), out int lineNumber)
            ? lineNumber
            : int.MaxValue;
    }

    private void PlayVoiceClip(int index, TextMeshProUGUI line)
    {
        voiceSource.Stop();

        if (dialogueVoiceClips == null
            || index >= dialogueVoiceClips.Length
            || dialogueVoiceClips[index] == null)
        {
            if (!missingVoiceWarningLogged[index])
            {
                Debug.LogWarning($"Chưa gán AudioClip lời thoại cho {line.gameObject.name}.", line);
                missingVoiceWarningLogged[index] = true;
            }

            return;
        }

        voiceSource.clip = dialogueVoiceClips[index];
        voiceSource.Play();
    }

    private void OnDisable()
    {
        if (voiceSource != null)
        {
            voiceSource.Stop();
        }
    }

    private IEnumerator TypeLine(TextMeshProUGUI line, int index)
    {
        line.ForceMeshUpdate();
        int characterCount = line.textInfo.characterCount;
        line.maxVisibleCharacters = 0;

        if (characterDelay <= 0f)
        {
            line.maxVisibleCharacters = characterCount;
            typingCoroutines[index] = null;
            yield break;
        }

        for (int visibleCharacters = 1; visibleCharacters <= characterCount; visibleCharacters++)
        {
            line.maxVisibleCharacters = visibleCharacters;
            yield return new WaitForSecondsRealtime(characterDelay);
        }

        typingCoroutines[index] = null;
    }
}
