using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Ads
{
    // 宣伝されているものの種類
    public enum AdCategory
    {
        Unknown = 0,
        Product = 1,     // 物品
        Service = 2,     // サービス
        Facility = 3,    // 施設（店舗・観光地など）
        Event = 4        // 期間イベント
    }

    // 位置情報（必要に応じて高度や屋内用のフロア情報などを拡張）
    [Serializable]
    public class GeoLocation
    {
        [Tooltip("緯度（WGS84）")]
        public double latitude;

        [Tooltip("経度（WGS84）")]
        public double longitude;

        [Tooltip("有効範囲の半径（メートル）。位置連動の表示可否判定に利用可能。不要なら0に。")]
        public float radiusMeters;

        [Tooltip("人間が読む住所や簡易説明（任意）")]
        public string addressNote;
    }

    // ローカル時刻（DateTime ではなく時刻だけを持つシリアライズ用）
    [Serializable]
    public struct LocalTime
    {
        [Range(0, 23)] public int hour;
        [Range(0, 59)] public int minute;

        public LocalTime(int h, int m)
        {
            hour = Mathf.Clamp(h, 0, 23);
            minute = Mathf.Clamp(m, 0, 59);
        }

        // 分で比較などに使う補助
        public int ToMinutes() => hour * 60 + minute;
        public override string ToString() => $"{hour:D2}:{minute:D2}";
    }

    // 時刻帯（開始<=終了の前提・24h跨ぎにしたい場合は2分割で表現）
    [Serializable]
    public class TimeRange
    {
        public LocalTime start;
        public LocalTime end;

        public bool Contains(LocalTime t)
        {
            var s = start.ToMinutes();
            var e = end.ToMinutes();
            var x = t.ToMinutes();
            return s <= x && x <= e;
        }

        public override string ToString() => $"{start} - {end}";
    }

    // 曜日ごとの営業時間（1日に複数帯を許容）
    [Serializable]
    public class DailyHours
    {
        public DayOfWeek dayOfWeek;
        public List<TimeRange> ranges = new List<TimeRange>();
    }

    // 広告のデータ本体
    [Serializable]
    public class AdData
    {
        [Tooltip("広告の一意なID（GUIDなど推奨）")]
        public string adId;

        [Tooltip("広告で宣伝している商品・施設・サービスの名称")]
        public string title;

        [Tooltip("宣伝対象の種類")]
        public AdCategory category = AdCategory.Unknown;

        [Tooltip("提供場所の情報（位置）")]
        public GeoLocation location;

        [Tooltip("提供/営業の時間帯情報（曜日×時間帯）")]
        public List<DailyHours> businessHours = new List<DailyHours>();

        [TextArea(3, 10)]
        [Tooltip("説明文")]
        public string description;

        [Tooltip("公式WebページなどのURL")]
        public string url;

        [Tooltip("広告画像のURL（PNG/JPEG）。空ならローカルのテクスチャ等を使用する想定")]
        public string imageUrl;

        // 任意: 有効期間（キャンペーンなど）
        [Tooltip("この広告自体の有効期間（UTC）: 空なら常時有効")]
        public string validFromUtcIso; // e.g., "2025-09-01T00:00:00Z"
        public string validToUtcIso;   // e.g., "2025-09-30T14:59:59Z"

        // ======= ユーティリティ =======

        public bool IsCurrentlyWithinValidityUtc(DateTime utcNow)
        {
            if (!string.IsNullOrEmpty(validFromUtcIso) &&
                DateTime.TryParse(validFromUtcIso, null, System.Globalization.DateTimeStyles.AdjustToUniversal, out var from) &&
                utcNow < from) return false;

            if (!string.IsNullOrEmpty(validToUtcIso) &&
                DateTime.TryParse(validToUtcIso, null, System.Globalization.DateTimeStyles.AdjustToUniversal, out var to) &&
                utcNow > to) return false;

            return true;
        }

        /// <summary>
        /// 指定のローカル日時（ユーザー端末のローカル想定）が営業時間内か簡易判定
        /// </summary>
        public bool IsOpenAtLocal(DateTime localNow)
        {
            if (businessHours == null || businessHours.Count == 0) return true; // 未設定なら常時OKとみなす
            var day = localNow.DayOfWeek;
            var t = new LocalTime(localNow.Hour, localNow.Minute);

            foreach (var dh in businessHours)
            {
                if (dh.dayOfWeek != day || dh.ranges == null) continue;
                foreach (var r in dh.ranges)
                {
                    if (r != null && r.Contains(t)) return true;
                }
            }
            return false;
        }
    }

    // クリックの保存用レコード（分析しやすい最小限の項目）
    [Serializable]
    public class AdClickRecord
    {
        public string adId;
        public string clickedAtUtcIso;       // UTC ISO8601
        public double userLat;               // クリック時のユーザー推定位置（任意）
        public double userLon;
        public string clientId;              // 端末/ユーザーを区別する任意のID（例：SystemInfo.deviceUniqueIdentifier 等）

        public AdClickRecord(string adId, DateTime utcNow, double userLat = 0, double userLon = 0, string clientId = null)
        {
            this.adId = adId;
            clickedAtUtcIso = utcNow.ToUniversalTime().ToString("o");
            this.userLat = userLat;
            this.userLon = userLon;
            this.clientId = string.IsNullOrEmpty(clientId) ? SystemInfo.deviceUniqueIdentifier : clientId;
        }
    }

    // 画像URL（任意・外部配信の想定）
    [Serializable]
    public class AdDataList
    {
        public List<AdData> items = new List<AdData>();
    }

    // ScriptableObject 化された広告カタログ
    [CreateAssetMenu(fileName = "AdCatalog", menuName = "Ads/Ad Catalog", order = 0)]
    public class AdCatalog : ScriptableObject
    {
        public List<AdData> items = new List<AdData>();
    }

    // AdData に画像URLを追加

    // クリックの簡易ストア（ローカルJSONに追記保存）
    public static class AdDataStore
    {
        private const string FileName = "ad_clicks.jsonl"; // 1行1JSONの NDJSON 形式で扱いやすく
        private static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        /// <summary>
        /// クリックを1行JSONとして追記保存（失敗してもアプリ動作を止めない設計）
        /// </summary>
        public static void AppendClick(AdClickRecord record)
        {
            try
            {
                var json = JsonUtility.ToJson(record);
                File.AppendAllText(FilePath, json + "\n");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[AdDataStore] AppendClick failed: {e.Message}");
            }
        }

        /// <summary>
        /// 保存済みクリックをすべて読み出し（メモリに載せて良い規模を想定）
        /// </summary>
        public static List<AdClickRecord> LoadAll()
        {
            var list = new List<AdClickRecord>();
            try
            {
                if (!File.Exists(FilePath)) return list;
                foreach (var line in File.ReadAllLines(FilePath))
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    var rec = JsonUtility.FromJson<AdClickRecord>(line);
                    if (rec != null) list.Add(rec);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[AdDataStore] LoadAll failed: {e.Message}");
            }
            return list;
        }
    }

    /// <summary>
    /// 広告カタログの取得・簡易フィルタ・画像のダウンロード（キャッシュ付き）
    /// </summary>
    public static class AdRepository
    {
        private static List<AdData> _ads = new List<AdData>();
        private static Dictionary<string, Texture2D> _texCache = new Dictionary<string, Texture2D>();

        public static IReadOnlyList<AdData> Ads => _ads;

        /// <summary>
        /// ScriptableObject(AdCatalog) からカタログを読み込み
        /// </summary>
        public static void LoadCatalog(AdCatalog catalog)
        {
            if (catalog == null)
            {
                _ads = new List<AdData>();
                Debug.LogWarning("[AdRepository] LoadCatalog received null catalog.");
                return;
            }
            _ads = catalog.items != null ? new List<AdData>(catalog.items) : new List<AdData>();
            Debug.Log($"[AdRepository] Catalog loaded from ScriptableObject: {_ads.Count} items");
        }

        /// <summary>
        /// JSON（AdDataList 形式）からカタログを読み込み
        /// </summary>
        public static void LoadCatalogFromJson(string json)
        {
            try
            {
                var wrapper = JsonUtility.FromJson<AdDataList>(json);
                _ads = (wrapper != null && wrapper.items != null) ? wrapper.items : new List<AdData>();
                Debug.Log($"[AdRepository] Catalog loaded: {_ads.Count} items");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[AdRepository] LoadCatalogFromJson failed: {e.Message}");
                _ads = new List<AdData>();
            }
        }

        /// <summary>
        /// Catalog を直接差し替え
        /// </summary>
        public static void SetCatalog(List<AdData> list)
        {
            _ads = list ?? new List<AdData>();
        }

        public static AdData GetById(string adId)
        {
            if (string.IsNullOrEmpty(adId)) return null;
            return _ads.Find(a => a != null && a.adId == adId);
        }

        /// <summary>
        /// 有効期間(UTC)と営業時間(ローカル)でフィルタ
        /// </summary>
        public static List<AdData> GetActiveAds(DateTime localNow, DateTime utcNow)
        {
            var result = new List<AdData>();
            foreach (var ad in _ads)
            {
                if (ad == null) continue;
                if (!ad.IsCurrentlyWithinValidityUtc(utcNow)) continue;
                if (!ad.IsOpenAtLocal(localNow)) continue;
                result.Add(ad);
            }
            return result;
        }

        /// <summary>
        /// ランダムに1件（無ければ null）
        /// </summary>
        public static AdData GetRandomActiveAd(DateTime localNow, DateTime utcNow)
        {
            var list = GetActiveAds(localNow, utcNow);
            if (list.Count == 0) return null;
            int idx = UnityEngine.Random.Range(0, list.Count);
            return list[idx];
        }

        /// <summary>
        /// 画像URLからTexture2Dを取得（キャッシュ有）するためのコルーチン
        /// 呼び出し側で StartCoroutine してください。
        /// </summary>
        public static System.Collections.IEnumerator LoadTextureCoroutine(string url, System.Action<Texture2D> onLoaded)
        {
            if (string.IsNullOrEmpty(url))
            {
                onLoaded?.Invoke(null);
                yield break;
            }

            if (_texCache.TryGetValue(url, out var cached))
            {
                onLoaded?.Invoke(cached);
                yield break;
            }

#if UNITY_2019_1_OR_NEWER
            using (var req = UnityEngine.Networking.UnityWebRequestTexture.GetTexture(url))
            {
                yield return req.SendWebRequest();
#if UNITY_2020_2_OR_NEWER
                if (req.result != UnityEngine.Networking.UnityWebRequest.Result.Success)
#else
                if (req.isNetworkError || req.isHttpError)
#endif
                {
                    Debug.LogWarning($"[AdRepository] Texture download failed: {req.error} ({url})");
                    onLoaded?.Invoke(null);
                }
                else
                {
                    var tex = UnityEngine.Networking.DownloadHandlerTexture.GetContent(req);
                    _texCache[url] = tex;
                    onLoaded?.Invoke(tex);
                }
            }
#else
            onLoaded?.Invoke(null);
            yield break;
#endif
        }
    }

    /// <summary>
    /// Quad 等に付与してクリックを記録し、必要ならURLを開くための軽量コンポーネント
    /// </summary>
    public class AdClickable : MonoBehaviour
    {
        [Tooltip("クリック記録に使う Ad ID")]
        public string adId;

        [Tooltip("クリック時に開くURL（空なら何もしない）")]
        public string targetUrl;

        // Editor/Standalone での簡易テスト用
        private void OnMouseDown()
        {
            LogAndOpen();
        }

        /// <summary>外部から呼び出してもOK（ポインタ実装からの中継など）</summary>
        public void LogAndOpen(double userLat = 0, double userLon = 0)
        {
            try
            {
                var rec = new AdClickRecord(adId, DateTime.UtcNow, userLat, userLon);
                AdDataStore.AppendClick(rec);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[AdClickable] Log failed: {e.Message}");
            }

            if (!string.IsNullOrEmpty(targetUrl))
            {
                Application.OpenURL(targetUrl);
            }
        }
    }

    /*
    概要:
      - AdData に imageUrl を追加（外部画像を配信可能）
      - AdRepository: カタログ読み込み、アクティブ広告の抽出、画像のダウンロード（キャッシュ）
      - AdClickable: クリック記録（AdDataStore.AppendClick）、URL起動

    Unityでの使用方法:
      1) カタログJSON（AdDataList 形式）を用意します。例:
         {
           "items": [
             {
               "adId": "shop-001",
               "title": "ラーメン花月",
               "category": 3,
               "location": { "latitude": 35.0, "longitude": 139.0, "radiusMeters": 500, "addressNote": "渋谷区" },
               "businessHours": [
                 { "dayOfWeek": 1, "ranges": [ { "start": { "hour": 11, "minute": 0 }, "end": { "hour": 22, "minute": 0 } } ] }
               ],
               "description": "背脂醤油",
               "url": "https://example.com",
               "imageUrl": "https://example.com/ad001.png",
               "validFromUtcIso": "2025-01-01T00:00:00Z",
               "validToUtcIso": "2026-01-01T00:00:00Z"
             }
           ]
         }
         ※ DayOfWeek は 0=Sunday ... 6=Saturday の整数。

      2) `AdCatalog` に ScriptableObject を割り当てる（Assets > Create > Ads > Ad Catalog で作成）。

      3) カタログのロード:
         - 任意のスクリプト（本PR内では DiagonalDirectionImage / AutomaticAdDisplay 側にもフィールドを追加）から
           AdRepository.LoadCatalogFromJson(textAsset.text) を一度だけ呼び出してください。

      4) クリック記録:
         - 自動で ad_clicks.jsonl に追記されます（Application.persistentDataPath）。
         - URL が設定されていれば Application.OpenURL で開きます。
    */
}