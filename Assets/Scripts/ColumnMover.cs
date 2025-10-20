using UnityEngine;

public class ColumnMover : MonoBehaviour
{
    public float speed = 50f;

    void Update()
    {
        // シンプルに毎フレーム左へ移動する
        transform.Translate(Vector2.left * speed * Time.deltaTime);
    }
}