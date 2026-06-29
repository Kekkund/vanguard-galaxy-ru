using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using UnityEngine;
using TMPro;

namespace VGCyrillicFont
{
    // Мод-плагин: добавляет глобальный запасной шрифт (Arial) для TextMeshPro,
    // чтобы кириллица из перевода XUnity.AutoTranslator рисовалась, а не была пустой.
    [BepInPlugin("vg.cyrillic.font", "VG Cyrillic Font Fallback", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        // --- Переключение языка по Alt+L (вызывает встроенный ToggleTranslation у XUnity) ---
        private bool _resolved;
        private object _xuaInstance;
        private MethodInfo _toggleMethod;

        private void Awake()
        {
            StartCoroutine(InstallFallback());
        }

        private void Update()
        {
            bool alt = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
            if (alt && Input.GetKeyDown(KeyCode.L))
            {
                ToggleLanguage();
            }
        }

        private void ToggleLanguage()
        {
            try
            {
                if (!_resolved)
                {
                    ResolveXua();
                }
                if (_xuaInstance != null && _toggleMethod != null)
                {
                    _toggleMethod.Invoke(_xuaInstance, null);
                    Logger.LogInfo("[CyrillicFont] Язык переключён (Alt+L).");
                }
                else
                {
                    Logger.LogWarning("[CyrillicFont] Переключатель XUnity не найден (Alt+L).");
                }
            }
            catch (Exception e)
            {
                Logger.LogError("[CyrillicFont] Toggle failed: " + e);
            }
        }

        private void ResolveXua()
        {
            Type tp = null;
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try { types = asm.GetTypes(); }
                catch { continue; }
                foreach (Type ty in types)
                {
                    if (ty.Name == "AutoTranslationPlugin") { tp = ty; break; }
                }
                if (tp != null) { break; }
            }
            if (tp == null) { return; }
            _toggleMethod = tp.GetMethod("ToggleTranslation", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
            UnityEngine.Object[] found = Resources.FindObjectsOfTypeAll(tp);
            if (found != null && found.Length > 0) { _xuaInstance = found[0]; }
            _resolved = (_xuaInstance != null && _toggleMethod != null);
        }

        private IEnumerator InstallFallback()
        {
            // Ждём, пока TMP инициализирует свои настройки (грузятся из Resources при первом тексте).
            int tries = 0;
            while (TMP_Settings.instance == null && tries < 1200)
            {
                tries++;
                yield return null;
            }
            if (TMP_Settings.instance == null)
            {
                Logger.LogError("[CyrillicFont] TMP_Settings не инициализировался — отмена.");
                yield break;
            }

            // Создаём динамический TMP-шрифт из системного Arial (в нём есть кириллица).
            TMP_FontAsset fallback = null;
            try
            {
                fallback = TMP_FontAsset.CreateFontAsset("Arial", "Regular", 90);
            }
            catch (Exception e)
            {
                Logger.LogError("[CyrillicFont] CreateFontAsset упал: " + e);
            }

            if (fallback == null)
            {
                Logger.LogError("[CyrillicFont] Не удалось создать Arial TMP font asset.");
                yield break;
            }
            fallback.name = "Arial Cyrillic Fallback";

            // Добавляем в глобальный список запасных шрифтов TMP.
            List<TMP_FontAsset> list = TMP_Settings.fallbackFontAssets;
            if (list == null)
            {
                list = new List<TMP_FontAsset>();
                TMP_Settings.fallbackFontAssets = list;
            }
            list.Add(fallback);
            Logger.LogInfo("[CyrillicFont] Глобальный кириллический fallback установлен. Шрифтов в списке: " + list.Count);

            // Перерисовываем уже показанный текст, чтобы он сразу подхватил кириллицу.
            yield return null;
            yield return null;
            RefreshAll();
            yield return new WaitForSeconds(2f);
            RefreshAll();
            LogFonts();
        }

        // Разово выводит в лог, какие шрифты использует игра — чтобы подобрать похожую кириллицу.
        private void LogFonts()
        {
            try
            {
                TMP_FontAsset def = TMP_Settings.defaultFontAsset;
                Logger.LogInfo("[CyrillicFont] DefaultFontAsset: " + (def != null ? def.name : "null"));
                HashSet<string> seen = new HashSet<string>();
                UnityEngine.Object[] texts = Resources.FindObjectsOfTypeAll(typeof(TMP_Text));
                foreach (UnityEngine.Object o in texts)
                {
                    TMP_Text t = o as TMP_Text;
                    if (t != null && t.font != null && seen.Add(t.font.name))
                    {
                        Logger.LogInfo("[CyrillicFont] GameFont: " + t.font.name);
                    }
                }
            }
            catch (Exception e)
            {
                Logger.LogError("[CyrillicFont] LogFonts failed: " + e);
            }
        }

        private void RefreshAll()
        {
            try
            {
                UnityEngine.Object[] texts = Resources.FindObjectsOfTypeAll(typeof(TMP_Text));
                int n = 0;
                foreach (UnityEngine.Object o in texts)
                {
                    TMP_Text t = o as TMP_Text;
                    if (t != null)
                    {
                        t.ForceMeshUpdate(true, true);
                        n++;
                    }
                }
                Logger.LogInfo("[CyrillicFont] Обновлено TMP_Text объектов: " + n);
            }
            catch (Exception e)
            {
                Logger.LogError("[CyrillicFont] RefreshAll упал: " + e);
            }
        }
    }
}
