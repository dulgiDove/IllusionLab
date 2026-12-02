# Illusion Lab

Illusion Lab은 Unity로 개발한 멀티플레이 착시 체험 게임입니다.

플레이어들은 여러 착시를 함께 체험하고, 각자의 판단에 따라 답을 제출한 뒤 결과를 확인할 수 있습니다.

## 실행 파일 다운로드

Windows 실행 파일은 아래 링크에서 다운로드할 수 있습니다.

[Illusion Lab 다운로드](https://drive.google.com/file/d/1V_M4fAR12meGVe6Fc1lYnGaiDXE-1aDh/view?usp=drive_link)

다운로드한 ZIP 파일의 압축을 해제한 뒤 다음 파일을 실행하면 됩니다.

`IllusionLab.exe`

## 실행 방법

1. 실행 파일을 다운로드하고 압축을 해제합니다.
2. `IllusionLab.exe`를 실행합니다.
3. 한 명의 플레이어가 Host로 방을 생성합니다. 싱글 플레이의 경우 방 생성 후 바로 게임을 시작할 수 있습니다.
4. 다른 플레이어는 생성된 Join Code를 입력해 참가합니다.
5. 모든 플레이어가 참가한 뒤 Host가 게임을 시작합니다.

## 프로젝트 구조

이 프로젝트에서 직접 개발한 주요 소스 파일과 게임 관련 에셋은 다음 경로에 있습니다.

`Assets/_Project/`

그 외 `Assets/` 내부 폴더에는 Unity 프로젝트 설정, 의존성, 가져온 리소스 및 프로젝트 실행에 필요한 보조 에셋이 포함되어 있습니다.

주요 Unity 프로젝트 구성은 다음과 같습니다.

```text
Assets/
├── _Project/        # 주요 개발 소스 및 게임 에셋
├── Settings/        # Unity 렌더링 및 설정 에셋
└── ...

Packages/            # Unity 패키지 설정
ProjectSettings/     # Unity 프로젝트 설정
```

## 개발 환경

- Unity 6
- C#
- Netcode for GameObjects
- Unity Multiplayer Services / Relay

## 지원 플랫폼

- Windows
