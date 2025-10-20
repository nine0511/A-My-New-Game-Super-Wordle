using UnityEngine;

public class Destroyer : MonoBehaviour
{
    // トリガーに何かが入ってきた時に呼ばれる関数
    private void OnTriggerEnter2D(Collider2D other)
    {
        // 入ってきたオブジェクトをシーンから削除する
        Destroy(other.gameObject);
    }
}