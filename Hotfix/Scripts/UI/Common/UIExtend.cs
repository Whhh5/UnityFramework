using System.Collections.Generic;
using System.Threading;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;


public static class UIExtend
{
    private readonly static Dictionary<Button, List<UnityAction>> _BtnActions = new();
    public static void AddListener(this Button btn, UnityAction callback)
    {
        if (!_BtnActions.TryGetValue(btn, out var list))
        {
            btn.onClick.AddListener(() => ButtonClick(btn));
            list = new();
            _BtnActions.Add(btn, list);
        }
        list.Add(callback);
    }
    public static void RemoveListener(this Button btn, UnityAction callback)
    {
        if (!_BtnActions.TryGetValue(btn, out var list))
            return;
        if (!list.Remove(callback))
            return;
        if (list.Count == 0)
        {
            _BtnActions.Remove(btn);
            btn.onClick.RemoveAllListeners();
        }
    }
    private static void ButtonClick(Button btn)
    {
        if (!_BtnActions.TryGetValue(btn, out var list))
            return;
        AudioMgr.Instance.Play(EnAudioId.UIBtn);
        for (int i = 0; i < list.Count; i++)
        {
            list[i].Invoke();
        }
    }


    public static void AddListener(this Toggle btn, UnityAction<bool> callback)
    {
        btn.onValueChanged.AddListener(callback);
    }
    public static void RemoveListener(this Toggle btn, UnityAction<bool> callback)
    {
        btn.onValueChanged.RemoveListener(callback);
    }
    public static void SetComValid(this Component com, bool valid)
    {
        if (com.TryGetComponent<UISwitchController>(out var controller))
        {
            controller.Switch(valid ? 0 : 1);
        }
    }

    private class ImageLoadData : IClassPoolInit
    {
        public LoadHandle handle;
        public EnLoadTarget loadTarget;
        public EnLoadStatus status;
        public CancellationTokenSource token;
        public void OnPoolDestroy()
        {
            handle = default;
            loadTarget = EnLoadTarget.None;
            status = EnLoadStatus.None;
            token = null;
        }

        public void OnPoolInit<T>(T userData) where T : IClassPool
        {
            token = new();
        }
    }
    private static readonly Dictionary<Image, ImageLoadData> _ImgLoadDatas = new();
    public static void LoadSprirte(this Image image, int loadTarget)
    {
        LoadSprirte(image, (EnLoadTarget)loadTarget);
    }
    public static async void LoadSprirte(this Image image, EnLoadTarget loadTarget)
    {
        if (_ImgLoadDatas.TryGetValue(image, out var loadData))
        {
            if (loadTarget == loadData.loadTarget)
                return;
            UnloadSprite(image);
        }

        loadData = ClassPoolMgr.Instance.Pull<ImageLoadData>();
        _ImgLoadDatas.Add(image, loadData);

        loadData.loadTarget = loadTarget;
        loadData.status = EnLoadStatus.Loading;
        var (isCancel, loadHandle) = await ABBLoadMgr.Instance.LoadAsync<Sprite>(loadTarget, loadData.token.Token)
            .SuppressCancellationThrow();
        if (!isCancel)
        {
            if (!_ImgLoadDatas.ContainsKey(image))
                return;
            loadData.status = EnLoadStatus.Finish;
            loadData.token = null;
            loadData.handle = loadHandle;
            var sprite = loadHandle.GetObject<Sprite>();
            if (sprite == null)
            {
            }
            image.sprite = sprite;
        }
    }
    public static void UnloadSprite(this Image image)
    {
        if (!_ImgLoadDatas.TryGetValue(image, out var loadData))
            return;
        switch (loadData.status)
        {
            case EnLoadStatus.Loading:
                loadData.token.Cancel();
                break;
            case EnLoadStatus.Finish:
                image.sprite = null;
                ABBLoadMgr.Instance.Unload(loadData.handle);
                break;
            default:
                break;
        }
        ClassPoolMgr.Instance.Push(loadData);
        _ImgLoadDatas.Remove(image);
    }
    public static void SetLanguageText(this TextMeshProUGUI txt, int langId)
    {
        var str = LanguageUtility.GetLanguage(langId);
        txt.SetText(str);
    }
    public static void SetLanguageText(this TextMeshProUGUI txt, int langId, params object[] format)
    {
        var str = LanguageUtility.GetLanguage(langId, format);
        txt.SetText(str);
    }


    private static readonly Dictionary<SpriteRenderer, ImageLoadData> _SpriteRenderLoadDatas = new();
    public static void LoadSprirte(this SpriteRenderer image, int loadTarget)
    {
        LoadSprirte(image, (EnLoadTarget)loadTarget);
    }
    public static async void LoadSprirte(this SpriteRenderer image, EnLoadTarget loadTarget)
    {
        if (_SpriteRenderLoadDatas.TryGetValue(image, out var loadData))
        {
            if (loadTarget == loadData.loadTarget)
                return;
            UnloadSprite(image);
        }

        loadData = ClassPoolMgr.Instance.Pull<ImageLoadData>();
        _SpriteRenderLoadDatas.Add(image, loadData);

        loadData.loadTarget = loadTarget;
        loadData.status = EnLoadStatus.Loading;
        var (isCancel, loadHandle) = await ABBLoadMgr.Instance.LoadAsync<Sprite>(loadTarget, loadData.token.Token)
            .SuppressCancellationThrow();
        if (!isCancel)
        {
            if (!_SpriteRenderLoadDatas.ContainsKey(image))
                return;
            loadData.status = EnLoadStatus.Finish;
            loadData.token = null;
            loadData.handle = loadHandle;
            var sprite = loadHandle.GetObject<Sprite>();
            if (sprite == null)
            {
            }
            image.sprite = sprite;
        }
    }
    public static void UnloadSprite(this SpriteRenderer image)
    {
        if (!_SpriteRenderLoadDatas.TryGetValue(image, out var loadData))
            return;
        switch (loadData.status)
        {
            case EnLoadStatus.Loading:
                loadData.token.Cancel();
                break;
            case EnLoadStatus.Finish:
                image.sprite = null;
                ABBLoadMgr.Instance.Unload(loadData.handle);
                break;
            default:
                break;
        }
        ClassPoolMgr.Instance.Push(loadData);
        _SpriteRenderLoadDatas.Remove(image);
    }
}
