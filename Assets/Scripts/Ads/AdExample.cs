using System;
using UnityEngine;
using Ads;

public class AdExample : MonoBehaviour
{
    public AdData ad; // インスペクタで設定

    // ボタンやクリック検知のコールバックから呼ぶ
    public void OnAdClicked(double userLat = 0, double userLon = 0)
    {
        if (ad == null) return;

        // クリックを保存
        var rec = new AdClickRecord(ad.adId, DateTime.UtcNow, userLat, userLon);
        AdDataStore.AppendClick(rec);

        // Web を開く（端末依存：モバイルでは外部ブラウザ、PCでは既定ブラウザ）
        if (!string.IsNullOrEmpty(ad.url))
        {
            Application.OpenURL(ad.url);
        }
    }

    // 表示判定の例
    public bool CanShowNow()
    {
        var nowUtc = DateTime.UtcNow;
        var nowLocal = DateTime.Now; // 端末ローカル時刻
        return ad.IsCurrentlyWithinValidityUtc(nowUtc) && ad.IsOpenAtLocal(nowLocal);
    }
}