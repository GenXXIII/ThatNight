using System;
using System.Collections.Generic;
using System.Reflection;
using ThatNight.ChapterOne;
using UnityEngine;

public static class ValidateSubtitleCoverage
{
    public static string Run()
    {
        var holder = new GameObject("Temporary subtitle coverage validator");
        var narrative = holder.AddComponent<ChapterOneNarrative>();
        var failures = new List<string>();
        int storyLines = 0, guestLines = 0;
        try
        {
            foreach (var method in typeof(ChapterOneNarrative).GetMethods(BindingFlags.Public | BindingFlags.Static))
            {
                if (method.ReturnType != typeof(List<DialogueLine>) || method.GetParameters().Length != 0) continue;
                foreach (var line in (List<DialogueLine>)method.Invoke(null, null))
                {
                    storyLines++;
                    var id = line.voiceId ?? narrative.GetVoiceIdForText(line.text);
                    if (string.IsNullOrWhiteSpace(narrative.GetKhmerLineText(id))) failures.Add(method.Name + ": " + line.text);
                }
            }
            foreach (var guest in UnityEngine.Object.FindObjectsByType<WeddingGuest>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                foreach (var text in new[] { guest.greeting, guest.weddingAnswer, guest.helpAnswer })
                {
                    if (string.IsNullOrWhiteSpace(text)) continue;
                    guestLines++;
                    if (string.IsNullOrWhiteSpace(narrative.GetKhmerLineText(narrative.GetVoiceIdForText(text)))) failures.Add(guest.displayName + ": " + text);
                }
            }
            if (failures.Count > 0) throw new Exception(string.Join("\n", failures));
            return $"PASS: {storyLines} authored story lines and {guestLines} live guest replies have Khmer translations.";
        }
        finally { UnityEngine.Object.DestroyImmediate(holder); }
    }
}
