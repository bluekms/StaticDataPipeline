namespace Sdp.Csv;

// 헤더가 틀려서 난 오류다. 어느 행을 읽다가 났는지는 뜻이 없어서 CsvLoader 가 행 번호를 붙이지 않는다.
internal sealed class CsvHeaderException(string message) : InvalidOperationException(message);
