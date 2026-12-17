using UnityEngine;
using UnityEngine.UI;

// 위아래가 뚫린 원(좌우 호 2개)을 텍스처 없이 메시로 그린다
public class UIArcRing : MaskableGraphic
{
    [SerializeField] private float _fThickness = 0.75f;
    [SerializeField] private float _fGapAngle = 40f;      // 위·아래 틈 각도(도)
    [SerializeField] private float _fFeather = 0.5f;       // 안팎 가장자리를 투명하게 번지게 하는 폭 — 회전 시 계단 현상(지글거림) 방지
    [SerializeField] private int _iSegmentsPerArc = 48;

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect rect = GetPixelAdjustedRect();
        float fOuter = Mathf.Min(rect.width, rect.height) * 0.5f - _fFeather;
        float fInner = Mathf.Max(0f, fOuter - _fThickness);
        float fArc = 180f - _fGapAngle;

        // 각도는 12시 방향 기준 시계방향 — 오른쪽 호, 왼쪽 호 순서
        AddArc(vh, rect.center, fInner, fOuter, _fGapAngle * 0.5f, fArc);
        AddArc(vh, rect.center, fInner, fOuter, 180f + _fGapAngle * 0.5f, fArc);
    }

    // 단면마다 정점 4개(안쪽 페더, 안쪽, 바깥쪽, 바깥쪽 페더)를 두고 띠 3개로 잇는다
    private void AddArc(VertexHelper vh, Vector2 vCenter, float fInner, float fOuter, float fStartDeg, float fArcDeg)
    {
        Color32 clear = color;
        clear.a = 0;
        int iStart = vh.currentVertCount;

        for (int i = 0; i <= _iSegmentsPerArc; i++)
        {
            float fRad = (fStartDeg + fArcDeg * i / _iSegmentsPerArc) * Mathf.Deg2Rad;
            Vector2 vDir = new Vector2(Mathf.Sin(fRad), Mathf.Cos(fRad));
            vh.AddVert(vCenter + vDir * Mathf.Max(0f, fInner - _fFeather), clear, Vector4.zero);
            vh.AddVert(vCenter + vDir * fInner, color, Vector4.zero);
            vh.AddVert(vCenter + vDir * fOuter, color, Vector4.zero);
            vh.AddVert(vCenter + vDir * (fOuter + _fFeather), clear, Vector4.zero);

            if (i == 0) continue;

            int iPrev = iStart + (i - 1) * 4;
            int iCur = iPrev + 4;
            for (int iBand = 0; iBand < 3; iBand++)
            {
                vh.AddTriangle(iPrev + iBand, iPrev + iBand + 1, iCur + iBand + 1);
                vh.AddTriangle(iPrev + iBand, iCur + iBand + 1, iCur + iBand);
            }
        }
    }
}
