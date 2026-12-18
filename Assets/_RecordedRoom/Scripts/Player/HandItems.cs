using UnityEngine;

namespace RecordedRoom.Player
{
    /// <summary>
    /// 왼손에 든 녹음기. 녹음 중엔 빨간 불이 깜빡이고, 재생 중엔 초록 불이 켜지며, 쓰는 동안 얼굴 쪽으로 들어 올린다.
    /// 화면 글자 없이도 녹음기 상태가 보이게 한다.
    /// </summary>
    [RequireComponent(typeof(TapeRecorder))]
    public class HandItems : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] Transform recorderModel;
        [SerializeField] Renderer led;
        [SerializeField] Light ledLight;
        [SerializeField] Vector3 loweredPosition = new Vector3(-0.24f, -0.24f, 0.42f);
        [SerializeField] Vector3 raisedPosition = new Vector3(-0.17f, -0.15f, 0.36f);
        [SerializeField] float raiseSpeed = 4f;

        TapeRecorder recorder;
        MaterialPropertyBlock block;
        float raise;

        void Awake()
        {
            recorder = GetComponent<TapeRecorder>();
            block = new MaterialPropertyBlock();
        }

        void LateUpdate()
        {
            if (recorderModel.gameObject.activeSelf != recorder.Owned) recorderModel.gameObject.SetActive(recorder.Owned);
            if (!recorder.Owned) return;
            var mode = recorder.CurrentMode;
            Color c;
            switch (mode)
            {
                case TapeRecorder.Mode.Recording:
                    c = Time.time % 1f < 0.5f ? new Color(1f, 0.08f, 0.05f) : new Color(0.25f, 0.02f, 0.01f);
                    break;
                case TapeRecorder.Mode.Playing:
                    c = new Color(0.2f, 1f, 0.3f);
                    break;
                default:
                    c = new Color(0.05f, 0.05f, 0.05f);
                    break;
            }

            block.SetColor(BaseColorId, c);
            block.SetColor(EmissionId, c * 2.5f);
            led.SetPropertyBlock(block);
            ledLight.color = c;
            ledLight.intensity = mode == TapeRecorder.Mode.Idle ? 0f : 0.25f;

            raise = Mathf.MoveTowards(raise, mode == TapeRecorder.Mode.Idle ? 0f : 1f, Time.deltaTime * raiseSpeed);
            recorderModel.localPosition = Vector3.Lerp(loweredPosition, raisedPosition, Mathf.SmoothStep(0f, 1f, raise));
        }
    }
}
