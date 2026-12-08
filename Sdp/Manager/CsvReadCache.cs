namespace Sdp.Manager;

// 같은 Record 로 만든 테이블들은 같은 CSV 를 읽는다. 읽기가 내려받기일 수 있어 한 번의 로드에서는 파일마다 한 번만 읽는다.
// 생성 코드가 모든 테이블의 읽기를 로드를 부른 스레드에서 차례로 시작하므로 잠그지 않는다.
internal sealed class CsvReadCache(Func<string, Task<string>> readCsvAsync)
{
    private readonly Dictionary<string, Task<string>> reads = new(StringComparer.Ordinal);

    public Task<string> ReadAsync(string fileName)
    {
        reads.TryGetValue(fileName, out var read);
        if (read is null)
        {
            read = StartRead(fileName);
            reads[fileName] = read;
        }

        return read;
    }

    public void Clear()
    {
        reads.Clear();
    }

    // readCsvAsync 가 Task 를 돌려주지 않고 바로 던져도 같은 파일을 다시 읽지 않도록 실패한 Task 로 바꿔 둔다.
    private Task<string> StartRead(string fileName)
    {
        try
        {
            return readCsvAsync(fileName);
        }
        catch (Exception error)
        {
            return Task.FromException<string>(error);
        }
    }
}
