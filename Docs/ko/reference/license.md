# 라이선스

StaticDataPipeline 은 **MIT 라이선스** 로 배포합니다. 전문은 저장소 루트의 [`LICENSE`](../../../LICENSE) 파일에 있습니다.

```
Copyright (c) 2024 bluekms
```

## 요약

- 상업적 용도와 비상업적 용도를 가리지 않고 사용, 수정, 재배포할 수 있습니다.
- 복제하거나 재배포할 때는 저작권 표시와 라이선스 전문을 함께 넣어야 합니다.
- 보증은 없습니다. 사용하면서 생긴 손해에 대해 저작권자는 책임지지 않습니다.

이 요약은 이해를 돕기 위한 것이고 효력은 `LICENSE` 파일의 전문에 있습니다.

## 의존 패키지

Sdp 와 도구는 다음 패키지를 참조합니다. 각 패키지는 그 패키지의 라이선스를 따릅니다.

|쓰는 곳|패키지|라이선스|
|-|-|-|
|`Sdp.dll`|`Microsoft.Extensions.Logging.Abstractions`|MIT|
|`Sdp.dll` (`netstandard2.1`)|`System.Collections.Immutable`|MIT|
|도구|`CommandLineParser`|MIT|
|도구|`ExcelDataReader`|MIT|
|도구|`FluentValidation`|Apache-2.0|
|도구|`ini-parser-netstandard`|MIT|
|도구|`Microsoft.CodeAnalysis.CSharp`|MIT|
|도구|`Microsoft.Extensions.Logging`, `Microsoft.Extensions.Logging.Console`|MIT|
|도구|`Serilog.Extensions.Logging`, `Serilog.Sinks.Console`, `Serilog.Sinks.File`|Apache-2.0|

- 라이선스 칸은 각 패키지가 NuGet 패키지 정보에 적어 둔 라이선스 식별자입니다. `CommandLineParser` 는 식별자 대신 라이선스 파일을 패키지에 넣어 배포하고 그 파일의 내용이 MIT 라이선스입니다.
- 도구는 실행 파일 하나에 .NET 런타임(MIT)과 이 패키지들, 이 패키지들이 의존하는 패키지를 포함해 배포합니다. 표에는 프로젝트가 직접 참조하는 패키지만 적었습니다. `Sdp.dll` 은 패키지를 포함하지 않으므로 프로젝트에서 직접 참조합니다. 참조하는 방법은 [설치](./installation.md#sdp-참조) 에서 설명합니다.

## 문의와 기여

오류 제보와 기능 제안은 [GitHub Issues](https://github.com/bluekms/StaticDataPipeline/issues) 로, 코드 기여는 Pull request 로 받습니다.

---

[목차](../README.md)
