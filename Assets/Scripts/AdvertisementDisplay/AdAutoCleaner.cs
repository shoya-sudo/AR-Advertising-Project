using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 一定距離より離れた広告オブジェクトを自動削除する。
/// - 判定条件：
///   1) タグが "AdObject"
///   2) もしくは AdMarker コンポーネントが付いている
/// - チェック間隔や距離はインスペクタから調整可能。
/// </summary>
public class AdAutoCleaner : MonoBehaviour
{
    [Header("基準となるユーザー（通常はメインカメラ）")]
    public Transform reference;                 // null の場合は Start で Camera.main を使う

    [Header("削除条件")]
    public float removeDistance = 10f;          // これ以上離れたら削除
    public bool useTagCheck = true;             // タグ "AdObject" を見る
    public bool useMarkerCheck = true;          // AdMarker を見る（タグを使わない場合の保険）

    [Header("検索設定")]
    public float checkInterval = 0.5f;          // 何秒ごとにチェックするか
    public bool searchSceneEachTime = true;     // 毎回シーンから探す（true推奨）

    // キャッシュ（searchSceneEachTime=false のとき使用）
    private readonly List<GameObject> candidates = new();

    private void Start()
    {
        if (reference == null && Camera.main != null)
        {
            reference = Camera.main.transform;
        }
        InvokeRepeating(nameof(ScanAndClean), checkInterval, checkInterval);
    }

    private void ScanAndClean()
    {
        if (reference == null) return;

        if (searchSceneEachTime)
        {
            CleanByScan();
        }
        else
        {
            CleanByCache();
        }
    }

    private void CleanByScan()
    {
        // タグ対象を集める
        if (useTagCheck)
        {
            var tagged = GameObject.FindGameObjectsWithTag("AdObject");
            foreach (var go in tagged)
                TryRemove(go);
        }

        // マーカー対象を集める
        if (useMarkerCheck)
        {
            var markers = Object.FindObjectsByType<AdMarker>(FindObjectsSortMode.None);
            foreach (var m in markers)
                if (m != null) TryRemove(m.gameObject);
        }
    }

    private void CleanByCache()
    {
        // 初回だけシーン走査
        if (candidates.Count == 0)
        {
            if (useTagCheck)
                candidates.AddRange(GameObject.FindGameObjectsWithTag("AdObject"));
            if (useMarkerCheck)
            {
                var markers = Object.FindObjectsByType<AdMarker>(FindObjectsSortMode.None);
                foreach (var m in markers) if (m != null) candidates.Add(m.gameObject);
            }
        }

        for (int i = candidates.Count - 1; i >= 0; i--)
        {
            var go = candidates[i];
            if (go == null) { candidates.RemoveAt(i); continue; }
            if (!IsAdObject(go)) { candidates.RemoveAt(i); continue; } // 誤混入の保険
            if (Vector3.Distance(reference.position, go.transform.position) > removeDistance)
            {
                Object.Destroy(go);
                candidates.RemoveAt(i);
            }
        }
    }

    private bool IsAdObject(GameObject go)
    {
        bool tagOk = useTagCheck && go.CompareTag("AdObject");
        bool markerOk = useMarkerCheck && go.GetComponent<AdMarker>() != null;
        return tagOk || markerOk;
    }

    private void TryRemove(GameObject go)
    {
        if (go == null) return;
        if (!IsAdObject(go)) return;
        if (Vector3.Distance(reference.position, go.transform.position) > removeDistance)
        {
            Object.Destroy(go);
        }
    }
}

/// <summary>
/// 広告オブジェクト識別用の空コンポーネント（任意）
/// タグ運用が難しい場合にこのマーカーで判別可能。
/// </summary>
public class AdMarker : MonoBehaviour { }

/*
使い方（概要）
- UnityEditorからTagを追加
- シーン内の任意の GameObject（例：空の "AdManager"）に AdAutoCleaner をアタッチ。
- reference は未指定なら自動で Camera.main を参照。手動で HMD カメラ等を指定してもOK。
- removeDistance と checkInterval を用途に合わせて調整。
- タグ運用なら、広告生成側で "AdObject" を設定（本回答で自動化済み）。
- タグを使いたくない場合は、広告生成時に AdMarker を AddComponent してください。
*/