namespace CLICommonLibrary;

// 원인이 명령줄 옵션이나 입력 파일의 상태에 있어 문구만 보고 고칠 수 있는 실패다. 도구는 스택 트레이스 없이 문구만 남긴다.
public sealed class CliInputException(string message, Exception? innerException = null)
    : Exception(message, innerException);
