# TIS-100 Korean Patch

TIS-100의 UI 텍스트를 한국어로 번역하는 모드.

DLL 인젝션에 [Unity Doorstop](https://github.com/NeighTools/UnityDoorstop)을 사용합니다.

## Screenshots

<img src="assets/entry.jpg" width="600">
<img src="assets/home.jpg" width="600">
<img src="assets/script.jpg" width="600">

## Install

[Releases](../../releases/latest)에서 zip을 다운로드한 뒤, 게임 폴더에 전부 복사합니다.

```
TIS-100/
  tis100.exe              (기존)
  winhttp.dll             ← 추가
  doorstop_config.ini     ← 추가
  TIS100Korean.dll        ← 추가
  translations.json       ← 추가
```

## Font

커스텀 폰트를 사용하려면 `.ttf` 또는 `.otf` 파일 하나를 게임 폴더에 배치합니다. 미지정 시 시스템 한글 폰트가 적용됩니다.

## Build

직접 빌드하려면:

```
dotnet build -c Release
```

게임 DLL 참조 경로는 `TIS100KoreanPatch.csproj`의 `GameDir` 속성에서 변경할 수 있습니다.

## Contributing

현재 번역은 완전하지 않을 수 있습니다. Issue 또는 Pull Request를 통한 기여를 환영합니다.

- `data/translations.json` — 번역 데이터 추가 및 수정
- `src/` — 패치 로직 개선
