using System.Globalization;

namespace UnitTest.Utility;

// 문서의 오류 예가 한글이라, 문구를 문서와 대조하는 테스트는 표시 언어를 한국어로 두고 실행한다.
public sealed class KoreanUiCulture : IDisposable
{
    private readonly CultureInfo saved = CultureInfo.CurrentUICulture;

    public KoreanUiCulture()
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ko");
    }

    public void Dispose()
    {
        CultureInfo.CurrentUICulture = saved;
    }
}
