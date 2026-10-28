# 지각 착시 멀티플레이 게임 데모 — Codex 구현 명세서

## 0. 프로젝트 목표

Unity 기반 2~4인 멀티플레이 지각 착시 게임의 플레이 가능한 데모를 제작한다.

플레이어들은 동일한 착시를 관찰하고 각자의 판단을 제출한다. 이후 실제 정답과 다른 플레이어들의 결과를 확인하며 점수를 경쟁한다.

이번 구현은 완성형 게임이 아니라 **핵심 게임 루프를 보여주기 위한 데모**다. 따라서 불필요한 확장 기능이나 과도한 추상화보다 안정적으로 전체 흐름이 동작하는 것을 우선한다.

### 핵심 경험

> 같은 것을 보고도 사람마다 다르게 판단할 수 있으며, 자신이 확신한 지각이 실제와 다를 수 있음을 다른 플레이어와 비교하며 경험한다.

---

## 1. Codex 작업 원칙

### 1.1 기존 프로젝트 우선

작업 시작 전 반드시 현재 Unity 프로젝트의 구조를 조사한다.

확인 항목:

- Unity 버전
- 현재 사용 중인 네트워크 라이브러리
- 설치된 패키지
- 기존 Scene
- 기존 Prefab
- 기존 Script 구조
- Input System 사용 여부
- NetworkManager 등 기존 네트워크 설정
- 기존 UI 시스템
- 기존 AudioMixer 존재 여부

이미 구현되어 있는 시스템이 있다면 가능한 한 재사용하고, 같은 역할의 시스템을 중복 생성하지 않는다.

`NetworkVariable`, `RPC` 등의 용어가 본 명세서에서 사용되지만, 실제 프로젝트의 네트워크 프레임워크에서 이에 대응하는 올바른 기능을 사용한다.

현재 프로젝트가 Netcode for GameObjects를 사용하고 있다면 해당 구조를 그대로 따른다.

### 1.2 부족한 세부사항 처리

명세서에 구현상 필요한 세부사항이 없을 경우 작업을 중단하지 않는다.

다음 순서대로 판단한다.

1. 현재 프로젝트 구조 조사
2. 현재 사용 중인 Unity/네트워크 패키지 공식 문서 조사
3. 기존 코드 패턴 확인
4. 가장 단순하고 안정적인 방법으로 구현

단, 게임의 큰 흐름이나 기획 의도를 임의로 변경해서는 안 된다.

조사를 통해 추가하거나 변경한 사항은 작업 완료 후 반드시 사용자에게 설명한다.

### 1.3 구현 후 보고

각 Milestone 완료 시 다음 내용을 보고한다.

- 구현 완료 항목
- 생성/수정한 주요 Script 및 Prefab
- 테스트 방법
- 발견한 문제
- 명세서에 없어서 자체 판단한 부분
- 조사한 기술적 내용
- 참고한 공식 문서 또는 자료
- 다음 Milestone에서 필요한 작업
- 현재 남아 있는 TODO

사용자에게 알리지 않고 중요한 설계를 변경하지 않는다.

### 1.4 Asset Policy

이번 프로젝트는 7일 내 데모 제작이 목표이므로 **아트 퀄리티보다 기능 구현과 핵심 경험 검증을 우선**한다.

에셋 관련 원칙은 다음과 같다.

- 프로젝트에 필요한 에셋이 없으면 우선 Unity 기본 Primitive, 간단한 Material, TextMeshPro, 기본 UI 요소 등을 사용해 Placeholder를 제작한다.
- Unity Asset Store 또는 신뢰할 수 있는 외부 에셋이 기능 구현이나 시각적 전달에 실질적으로 도움이 된다면 사용 가능하다.
- 무료 에셋은 필요에 따라 사용할 수 있으나, 프로젝트 목적에 비해 지나치게 무겁거나 불필요하게 큰 패키지는 피한다.
- 유료 에셋은 사용자 승인 없이 구매하지 않는다.
- 외부 패키지 또는 에셋을 추가할 경우 현재 Unity 버전 및 프로젝트 패키지와의 호환성을 먼저 확인한다.
- 외부 에셋을 사용했다면 작업 완료 보고에서 **어떤 에셋을 사용했는지, 왜 사용했는지, 어느 기능에 사용했는지** 설명한다.
- 핵심 게임 로직은 특정 외부 에셋에 강하게 종속되지 않도록 구현한다. 가능하면 Prefab/Material/Model을 교체해도 기능 코드가 유지되는 구조를 사용한다.
- Ebbinghaus, Jastrow, Müller-Lyer 등 착시 핵심 오브젝트는 단순 도형, Mesh, LineRenderer, UI Graphic 등으로 정확하게 직접 제작할 수 있다면 외부 에셋보다 자체 제작을 우선한다.
- Door, Mirror, Player Character, Portal/VFX, UI Icon 등은 필요하면 외부 에셋을 사용할 수 있다. 다만 데모 구현 속도와 안정성을 우선한다.
- 적절한 최종 에셋을 즉시 구하기 어렵다면 기능 구현을 멈추지 말고 Placeholder를 사용한다.
- Placeholder를 사용한 부분과 이후 교체가 필요한 시각 요소는 Milestone 완료 보고에서 명시한다.
- 저작권, 라이선스, 재배포 조건이 불명확한 에셋은 사용하지 않는다.

---

## 2. 네트워크 설계 원칙

모든 기능을 설계할 때 다음 세 가지 관점으로 구분한다.

### 2.1 Server Authority

게임 진행과 결과에 영향을 주는 값의 최종 결정권은 Host/Server가 가진다.

대표적으로:

- 현재 게임 상태
- 현재 Map ID
- 게임 시작
- 게임 종료
- Stage 상태
- 정답
- 플레이어 답안
- 점수
- 순위
- StageCompleted
- Door 상태
- 다음 Stage 이동
- 종료 선택
- 방 Join 가능 여부

### 2.2 Server Time Sync

모든 플레이어가 같은 시점을 기준으로 판단해야 하는 기능은 Server Time을 기준으로 한다.

대표적으로:

- 문제 제한시간
- Stage 종료시간
- 정답 공개 시작시간
- 정답 공개 후 10초
- 다음 맵 진입 제한 60초
- Client Reconnect 제한 3분

가능하면 각 Client가 독립적으로 `deltaTime`을 누적하여 중요한 게임 타이머를 결정하지 않는다.

예:

```text
RemainingTime = StageEndServerTime - CurrentServerTime
```

### 2.3 Local Authority

다른 플레이어의 게임 결과에 영향을 주지 않는 기능은 Local에서 처리한다.

대표적으로:

- 자기 플레이어 이동
- 자기 플레이어 카메라
- 입력 처리
- Settings UI
- BGM / SFX 볼륨
- 문제 UI 접기/펴기
- 개인 화면 연출
- Collection UI

플레이어 이동은 치팅 검증을 구현하지 않는다.

자기 캐릭터 이동은 Owner/Local Authority를 사용하고 위치와 회전만 다른 플레이어에게 동기화한다.

---

## 3. Network State / RPC 원칙

다음 기준을 따른다.

> 재접속한 플레이어도 알아야 하는 정보라면 State로 유지한다.

> 그 순간 발생하고 지나가는 요청 또는 연출이라면 RPC/Event를 사용한다.

예를 들어 Door는 다음처럼 구성한다.

- `DoorState = Open` → State
- 문 열림 효과 실행 → RPC 또는 State 변경 감지 후 Local 연출

RPC를 놓쳤다고 해서 게임의 현재 상태를 알 수 없게 만들어서는 안 된다.

---

## 4. 전체 게임 흐름

```text
Main Menu
→ Game Start
→ Create Room / Join Room
→ Multiplayer Lobby
→ Host가 게임 시작 버튼 사용
→ 신규 Join 차단
→ 첫 Map Module 생성
→ Door Open
→ Stage 진행
→ 정답 공개
→ 점수 반영
→ Next Stage 또는 End Game
→ 다음 Map Module 또는 게임 종료 공간
→ Result
→ Host가 Replay 또는 Quit 결정
```

---

## 5. Main Menu

메인 화면 중앙에 다음 세 버튼을 배치한다.

- Game Start
- Collection
- Settings

화면 우상단에는 게임 종료 버튼이 있다.

종료 버튼은 탈출구 느낌의 아이콘을 사용한다.

클릭하면 확인 Panel을 표시한다.

Panel 내용:

`정말 종료하시겠습니까?`

버튼:

- 체크 표시 → 실제 게임 종료
- X 표시 → Panel 닫기

ESC 입력으로 현재 열린 일반 Panel을 닫을 수 있어야 한다.

---

## 6. Settings

Settings 버튼을 누르면 Settings Panel을 표시한다.

### Display Mode

- Windowed
- Fullscreen

### Resolution

Dropdown 방식.

기본 후보:

- 1280 × 720
- 1920 × 1080
- 2560 × 1440

현재 프로젝트나 실행 환경상 더 적절한 값이 있다면 조정 가능하나 완료 보고에서 설명한다.

### Audio

Slider:

- BGM Volume
- SFX Volume

가능하면 AudioMixer를 사용한다.

설정값은 게임 재실행 후에도 유지되도록 Local Save한다.

ESC로 Settings Panel을 닫을 수 있다.

---

## 7. Collection

메뉴 이름은 `Collection`으로 한다.

Collection은 업적 시스템이 아니라 **Stage 경험 기록 및 진행도 확인 공간**이다.

전체 Stage/Map 개수만큼 Grid 형태의 Slot을 배치한다.

### 미플레이

빈 Slot.

### 플레이 경험 있음

해당 Stage 이미지 표시.

### 정답 성공

Stage 이미지 우하단에 초록색 체크 표시.

데이터는 Local Save로 관리한다.

확장 가능한 데이터 구조로 만든다.

예:

```text
StageId
Played
Correct
```

현재 데모에는 3개 Stage를 기준으로 하지만 Stage 추가가 가능해야 한다.

---

## 8. Game Start

Game Start 버튼을 누르면 Panel을 표시한다.

버튼:

- Create Room
- Join Room

---

## 9. Create Room

Create Room을 선택하면 Multiplayer Lobby를 생성한다.

Host는 Lobby Room 안에서 1인칭으로 이동할 수 있다.

Lobby Room은 단순한 정사각형 공간이다.

한쪽 벽에는 다음 요소가 있다.

- 게임 시작 Door
- Door 옆 Start Button

Start Button은 Host만 사용할 수 있다.

---

## 10. Room Code

방 생성 시 Room Code를 생성한다.

화면 상단에 표시한다.

예:

```text
ROOM CODE : ABC123
```

Client는 다음 흐름으로 참가한다.

```text
Main Menu
→ Game Start
→ Join Room
→ Room Code 입력
→ 해당 Room 참가
```

게임 시작 이전에만 신규 Client 참가를 허용한다.

게임이 시작되면 신규 Join을 차단한다.

Reconnect 대상 Client는 예외다.

---

## 11. Lobby Player UI

화면 우측에 참가자 정보를 표시한다.

예:

```text
Players 2 / 4

Player01
Player02
```

최대 인원:

`4`

Lobby에 입장하거나 나가면 즉시 갱신한다.

모든 Client가 동일한 참가자 정보를 확인할 수 있어야 한다.

---

## 12. Lobby Player Character

Lobby에서는 플레이어들이 서로의 Character를 볼 수 있다.

동기화 대상:

- Position
- Rotation
- Player Name

플레이어 이동은 Local/Owner Authority를 사용한다.

이번 데모에서는 이동 치팅 검증은 구현하지 않는다.

---

## 13. Mirror Interaction

Lobby 안에는 Mirror Object가 존재한다.

플레이어가 가까이 가서 Interaction Key를 누르면 Character 설정 UI가 열린다.

최종 게임에서는 Character Customization 기능으로 확장할 예정이지만 현재 데모에서는 구현하지 않는다.

현재 활성 기능:

`Player Name Change`

이름 변경 시 다른 Client들의 Player List에도 변경된 이름이 반영되어야 한다.

향후 Customization Tab을 추가하기 쉽게 구조만 확장 가능하게 만든다.

---

## 14. Host Game Start

Host가 Lobby Door 옆 Start Button을 누르면 게임을 시작한다.

처리:

- Room 상태를 Playing으로 변경
- 신규 Join 차단
- Player List UI 제거
- Score Ranking UI 활성화
- 첫 Stage Map ID 결정
- Map Module 생성
- Door 진행 연출
- 생성 후 Door Open

별도의 Client별 `MapReady` 확인 과정은 구현하지 않는다.

---

## 15. Map Module 시스템

모든 Stage Map은 독립적인 Prefab Module이다.

모든 Map Module은 최소 다음 Transform/GameObject를 가진다.

- EnterPoint
- StageEntryLine
- ForceMovePoint
- Stage Area
- ExitPoint
- NextStage Door
- NextStage Button
- EndGame Door
- EndGame Button

기본 구조:

```text
EnterPoint
→ 진입 통로
→ StageEntryLine
→ ForceMovePoint
→ Stage 공간
→ ExitPoint / NextStage Door
```

Stage 공간은 정사각형 또는 직사각형 구조를 기본으로 한다.

---

## 16. Map 생성

다음 Map 종류는 Host/Server가 결정한다.

현재 Map ID는 Network 상태로 유지한다.

Client는 해당 Map ID를 기준으로 동일한 Map Prefab을 생성한다.

별도의 Client `MapReady` ACK는 기다리지 않는다.

Host 측에서 필요한 Map 생성 처리가 완료되면 Door를 Open 상태로 변경한다.

---

## 17. Door Loading 연출

다음 Map 생성 중 Door는 즉시 열리지 않는다.

기본 상태:

- Door Lamp = Red

Map 생성 중 가능한 연출:

- 문이 약간 흔들림
- 기계 작동음
- Light 점멸

Map 생성 완료:

- Door Lamp → Green
- Door Open Animation

Door의 실제 상태는 Server Authority로 결정한다.

Visual Animation은 Client에서 재생 가능하다.

---

## 18. Stage 진입 및 이전 Map 제거

플레이어들이 Door를 지나 다음 Map으로 이동한다.

`StageEntryLine`은 모든 Player가 해당 Stage에 들어왔는지를 확인하는 기준선이다.

현재 연결되어 있는 모든 Player가 기준선을 통과하면:

- 이전 Door Close
- 이전 Map 제거 가능

단, 무한 대기를 방지하기 위해 Door가 열린 시점부터 Server Time 기준 60초 제한을 둔다.

60초 후에도 기준선을 통과하지 않은 연결 상태 Player가 존재하면 해당 Player를 현재 Map의 `ForceMovePoint`로 강제 이동한다.

`ForceMovePoint`는 Trigger 경계 위가 아니라 `StageEntryLine`을 확실하게 통과한 안전한 위치에 둔다.

강제 이동 후 이전 Map을 제거할 수 있다.

---

## 19. Stage 공간

Stage는 기본적으로 통로형 구조다.

일정 구간 이후 통로 옆 벽 일부가 Glass로 되어 있다.

Glass 너머에는 플레이어가 직접 들어갈 수 없는 Observation Room이 존재한다.

Observation Room 안에는 착시 관련 Object를 배치한다.

플레이어는 Glass를 통해 착시 Object를 관찰한다.

---

## 20. Stage 공통 상태

Stage 상태는 최소 다음과 같이 구성한다.

```text
Entering
→ Question
→ Reveal
→ Completed
```

Stage의 현재 상태는 Server Authority로 관리한다.

---

## 21. Stage 시작

현재 연결되어 있는 모든 Player가 StageEntryLine을 통과하거나 60초 Force Move 처리가 완료되면 Stage Question을 시작한다.

Question 시작 시 화면 하단에 Question UI를 표시한다.

---

## 22. Question UI

Question UI는 화면 하단에 표시한다.

스타일은 제공된 참고 이미지처럼 게임 화면 위에 자연스럽게 겹쳐지는 Story/Dialogue형 Panel을 기준으로 한다.

내용:

- Stage 이름 또는 Stage 번호
- 문제 설명
- 선택지
- 남은 시간

예:

```text
두 중심 원의 실제 크기는 어떻게 되어 있을까요?

[왼쪽이 더 크다] [같다] [오른쪽이 더 크다]
```

---

## 23. Question UI 접기

Question UI 우상단에 Fold 버튼을 둔다.

Fold 버튼 클릭:

- Question UI 숨김
- 화면 우하단에 작은 Expand 버튼 생성/활성화

Expand 버튼 클릭:

- Question UI 다시 표시
- Expand 버튼 숨김

이 상태는 Local이다.

한 Player가 UI를 접어도 다른 Player에게 영향을 주지 않는다.

---

## 24. Stage Timer

각 Map Prefab은 자체 Question Time Limit 값을 가진다.

예:

```text
QuestionTimeLimit
```

값은 Stage마다 다르게 설정할 수 있어야 한다.

Server Time 기반으로 처리한다.

다음 둘 중 먼저 발생하면 Question 종료:

1. 현재 연결된 모든 Player가 Answer 제출
2. QuestionTimeLimit 종료

시간 종료 시 미제출 Player는 미응답으로 처리한다.

---

## 25. Answer 구조

확장성을 고려하여 Answer를 하드코딩하지 않는다.

예:

```text
AnswerType
- Left
- Equal
- Right
```

각 Stage Prefab 또는 Stage Data는 `CorrectAnswer`를 가진다.

현재 데모에서는 모든 Stage의 CorrectAnswer를 `Equal`로 설정한다.

향후 실제 크기가 다른 변형 Stage를 만들 수 있어야 한다.

---

## 26. Answer 제출

Player가 Answer를 선택하면 Server에 제출한다.

Server가 답안을 저장한다.

한 번 제출 완료한 답은 기본적으로 수정할 수 없게 한다.

Answer 제출 정보는 Reconnect 상황에서도 필요한 경우 복원 가능하도록 Server 상태 데이터에 유지한다.

---

## 27. Reveal

모든 Player가 제출하거나 제한시간이 종료되면 Stage 상태를 Reveal로 변경한다.

Reveal UI를 표시한다.

표시 내용:

- 실제 정답
- 자신의 선택
- 정답 여부
- 착시에 대한 간단한 설명

가능하면 Stage Object 자체에도 Reveal 연출을 적용한다.

예:

Ebbinghaus Stage에서 주변 원을 숨기고 두 중심 원만 남겨 실제 크기가 동일하다는 것을 확인하게 한다.

Reveal 상태 시작 시 Server Time을 기록한다.

---

## 28. Score

현재 데모의 기본 점수:

- Correct → +100
- Incorrect → +0
- No Answer → +0

점수는 Server Authority다.

향후 점수식을 변경하기 쉽게 별도 Score 계산 함수 또는 설정값으로 만든다.

---

## 29. Score Ranking UI

게임이 시작하면 Lobby의 우측 Player List UI를 숨긴다.

같은 위치 또는 유사한 위치에 Score Ranking UI를 표시한다.

표시:

```text
Rank / Name / Score
```

점수가 높은 순서대로 실시간 정렬한다.

예:

```text
1. PlayerA — 300
2. PlayerB — 200
3. PlayerC — 100
```

정답 Reveal 후 점수를 계산하고 Ranking UI를 갱신한다.

---

## 30. Stage 완료

Reveal UI가 표시된 후 Server Time 기준 10초가 지나면:

```text
StageCompleted = true
```

그 전에는:

- NextStage Button 비활성화
- EndGame Button 비활성화

StageCompleted 후:

- NextStage Button 활성화
- EndGame Button 활성화

두 버튼 모두 Host Only Interaction으로 한다.

---

## 31. Next Stage

Host가 NextStage Button을 누른다.

중복 입력을 막는다.

처리:

- 다음 Map ID 결정
- 다음 Map Prefab 생성
- Door Loading 연출
- Door Open
- 60초 Stage 이동 Timer 시작

같은 구조를 반복한다.

---

## 32. End Game Door

각 Stage에는 Enter/Exit 방향과 별개로 EndGame Door가 하나 존재한다.

StageCompleted가 True일 때만 Button 사용 가능하다.

Host가 EndGame Button을 사용하면 Door가 열린다.

Door 너머에는 일반적인 방 대신 신비로운 장막/Portal 느낌의 VFX 공간을 배치한다.

Host가 해당 영역을 통과하면 게임 종료 절차를 시작한다.

---

## 33. Result

게임 종료 시 모든 Player에게 Result Panel을 표시한다.

최소 표시:

- Player 이름
- 최종 점수
- 최종 순위

Collection용 Stage 결과도 이때까지 정상 저장되어 있어야 한다.

---

## 34. 게임 종료 후 Host UI

Result 확인 후 Host에게 다음 선택지를 표시한다.

- Replay
- Quit

### Replay

현재 게임용 Map 상태를 정리한다.

남아 있는 Player들과 함께 최초 Multiplayer Lobby Room으로 돌아간다.

Room을 다시 Waiting 상태로 만든다.

신규 Join을 다시 허용한다.

Host가 다시 Start Button을 눌러 새로운 게임을 시작할 수 있다.

### Quit

현재 Room 종료.

모든 남아 있는 Player를 Main Menu로 이동시킨다.

---

## 35. 게임 종료 후 Client UI

Host가 Replay/Quit를 선택하는 동안 일반 Client에게 표시:

`호스트의 선택을 기다리고 있습니다.`

버튼:

`Leave`

Client가 Leave를 누르면 해당 Client만 Room에서 나가 Main Menu로 이동한다.

그 후 Host가 Replay를 선택해도 이미 Leave한 Client는 다시 Lobby로 이동하지 않는다.

---

## 36. Demo Stage

현재 데모에서는 3개의 간단한 Stage를 제작한다.

### Stage 01 — Ebbinghaus Illusion

Glass Observation Room 안에 Ebbinghaus 착시 Object 배치.

실제 두 중심 원 크기는 동일하다.

Question:

`두 중심 원의 실제 크기는 어떻게 되어 있을까요?`

Answer:

- Left
- Equal
- Right

CorrectAnswer:

`Equal`

### Stage 02 — Jastrow Illusion

Glass Observation Room 안에 Jastrow 착시 Object 배치.

실제 두 도형 크기는 동일하다.

Question:

`두 도형의 실제 크기는 어떻게 되어 있을까요?`

Answer:

- 위쪽이 더 크다
- 같다
- 아래쪽이 더 크다

CorrectAnswer:

`Equal`

### Stage 03 — Müller-Lyer Illusion

Glass Observation Room 안에 Müller-Lyer 착시 Object 배치.

실제 두 중심 선의 길이는 동일하다.

Question:

`두 선의 실제 길이는 어떻게 되어 있을까요?`

Answer:

- 위쪽이 더 길다
- 같다
- 아래쪽이 더 길다

CorrectAnswer:

`Equal`

---

## 37. Stage 확장성

현재 데모의 세 Stage 정답은 모두 Equal이지만 코드에서는 Equal을 하드코딩하지 않는다.

향후 같은 착시에서도:

- Left
- Equal
- Right

정답이 모두 가능하도록 Stage Data와 UI를 설계한다.

Stage 추가 시 공통 Stage 시스템을 수정하지 않고 새로운 Map Prefab/Data만 추가할 수 있는 구조를 목표로 한다.

---

## 38. Client Disconnect

게임 도중 일반 Client가 연결을 잃더라도 즉시 Session Player 정보를 삭제하지 않는다.

Server는 해당 Player를 `Disconnected` 상태로 유지한다.

Server Time 기준 3분 동안 Reconnect 기회를 제공한다.

보존해야 할 정보 최소 예시:

- Reconnect ID 또는 Token
- Player Name
- Score
- Connection State
- Disconnect Time
- 현재 제출 여부
- 현재 Answer
- 현재 Session에서 필요한 Player 정보

Player NetworkObject가 사라져도 복구할 수 있도록 Server 측 별도 Session Player 데이터 구조를 유지한다.

예:

```text
Dictionary<ReconnectId, SessionPlayerData>
```

또는 현재 Network Framework에 적합한 동등 구조.

---

## 39. Reconnect

게임 시작 이후 일반 신규 Join은 불가능하다.

단, 기존 Session Player가 3분 안에 돌아오는 경우 Reconnect는 허용한다.

Reconnect 시:

- 기존 Player 식별
- 기존 이름 복원
- 기존 Score 복원
- 현재 Session 데이터 복원
- 현재 Map ID 확인
- 현재 Map 생성
- 현재 진행 중인 Stage 상태 동기화
- 현재 Map ForceMovePoint 또는 안전한 진입 위치로 Player 이동

과거 Stage를 다시 재생하지 않는다.

항상 현재 Server 상태에 합류한다.

---

## 40. Reconnect 중 Stage 진행

Reconnect Player가 돌아왔을 때 Stage 상태에 따라 처리한다.

### Question 상태

남은 시간이 있다면 현재 Question 참여 가능.

남은 시간:

```text
StageEndServerTime - CurrentServerTime
```

### Reveal 상태

이미 종료된 Question의 Answer 제출은 허용하지 않는다.

현재 정답/Reveal 정보만 확인한다.

해당 문제 미제출이라면 0점 처리.

### Completed 상태

현재 Stage 완료 상태에 합류하고 다음 진행을 기다린다.

---

## 41. 3분 Reconnect Timeout

Disconnect 후 Server Time 기준 3분 이상 복귀하지 않으면:

- Session Player 영구 제거
- Reconnect 권한 제거
- 해당 게임에서 제외

남은 Player만으로 게임을 계속 진행한다.

Reconnect 가능 시간을 계산할 때 Server Time을 사용한다.

---

## 42. 진행 판정과 Disconnect

`모든 Player가 제출했는가?`

또는

`모든 Player가 StageEntryLine을 통과했는가?`

같은 판정에서 현재 Disconnect 상태인 Player 때문에 게임이 무한 대기하지 않아야 한다.

현재 정상 연결된 Player를 기준으로 진행 여부를 판단한다.

Reconnect Player는 복귀 후 현재 Server 상태에 합류한다.

---

## 43. Host Disconnect

Host Migration은 구현하지 않는다.

Host 연결이 끊기면 모든 Client에게 별도 Panel을 표시한다.

내용 예:

`호스트와의 연결이 종료되었습니다.`

버튼:

`Main Menu`

버튼을 누르면 해당 Client를 Main Menu로 이동시킨다.

Host 이전 기능은 이번 Demo 범위 밖이다.

---

## 44. 중복 요청 방지

Network 지연 또는 반복 입력으로 인해 같은 이벤트가 여러 번 실행되지 않도록 보호한다.

예:

- Answer는 Player당 한 번만 제출
- NextStage 요청 중 추가 NextStage 요청 무시
- EndGame 시작 후 추가 EndGame 요청 무시
- Replay 처리 중 중복 Replay 무시
- Door Open 상태에서 Open 요청 무시

필요한 경우 Server 상태 Flag 또는 State Machine을 사용한다.

---

## 45. 저장 데이터

이번 Demo에서 Local 저장이 필요한 데이터:

### Settings

- Fullscreen / Windowed
- Resolution
- BGM Volume
- SFX Volume

### Collection

Stage별:

- StageId
- Played
- Correct

필요하면 JSON Save 또는 PlayerPrefs 등 현재 프로젝트에 가장 적합한 단순한 방식을 사용한다.

과도한 Save Framework는 만들지 않는다.

---

## 46. 구현 범위 밖

현재 Demo에서는 다음 기능을 구현하지 않는다.

- Character 외형 Customization
- Host Migration
- 완전한 Anti-Cheat
- Player Movement Server Validation
- 계정 시스템
- 온라인 영구 Ranking
- 복잡한 Matchmaking
- Voice Chat
- 복잡한 Inventory
- Skill
- Item
- Story Campaign
- Shop
- 추가 Audio Illusion Stage
- 대규모 Addressables 시스템
- Dedicated Server

현재 요구사항을 만족하는 데 필요하지 않다면 추가하지 않는다.

---

# Milestones

## Milestone 1 — Core Local Foundation

### 목표

게임의 Local 기본 구조와 공통 시스템 구축.

### 구현

- Main Menu
- Exit Confirmation
- Settings
- Settings Save
- Collection UI
- Collection Save 구조
- Player FPS Movement
- Interaction 기본 시스템
- 공통 UI Panel 및 ESC 처리
- 기본 Scene 구조 정리

### 완료 조건

Main Menu에서 모든 Menu가 정상 동작하고, Settings를 변경/저장할 수 있으며, Player가 Test Scene에서 FPS 방식으로 이동하고 Interaction을 사용할 수 있다.

이 단계에서 아직 완전한 Multiplayer 게임 플레이는 요구하지 않는다.

Milestone 완료 후 결과를 사용자에게 보고한다.

---

## Milestone 2 — Multiplayer Lobby

### 목표

2~4명이 실제 동일 Room에 입장할 수 있는 Multiplayer Lobby 완성.

### 구현

- Create Room
- Room Code
- Join Room
- 2~4 Player 연결
- Player Character Network 동기화
- Owner/Local Movement
- Player Position 및 Y축 Rotation 동기화
- Player Name
- Lobby Player List
- Players X/4
- Mirror Interaction
- Name Change
- Host-only Start Button
- 게임 시작 후 신규 Join Lock
- Host Disconnect 기본 처리
- Session Player 데이터 구조 기초

### Player Character

- Project에 추가된 YBot.fbx를 Player Character Visual로 사용한다.
- YBot은 Network Player Prefab의 Visual 자식으로 배치한다.
- Network/Movement 로직이 YBot 모델 자체에 의존하지 않도록 구성한다.
- 향후 Character Model을 쉽게 교체할 수 있는 구조로 만든다.
- Milestone 2에서는 Walk/Run Animation 구현은 필요하지 않다.
- 향후 Animator 및 NetworkAnimator를 이용한 Animation 동기화를 추가할 수 있도록 확장 가능한 구조로 구현한다.
- Local Player의 First Person Camera에서 자신의 Character Mesh가 시야를 방해하지 않도록 처리한다.

### 완료 조건

Host가 방을 만들고 다른 Client가 Room Code로 참가할 수 있어야 한다.

각 Client는 서로의 YBot Character, 위치, Y축 회전, 이름을 볼 수 있어야 한다.

Mirror를 통해 이름을 변경하면 다른 Client와 Lobby Player List에도 반영되어야 한다.

Host만 게임 시작 버튼을 사용할 수 있어야 한다.

게임 시작 후 신규 Join이 차단되어야 한다.

Milestone 완료 후 Multiplayer 테스트 결과를 보고한다.

Milestone 3은 시작하지 않는다.

---

## Milestone 3 — Modular Map & Stage Transition

### 목표

Lobby에서 실제 Stage Map Module로 자연스럽게 이동할 수 있는 시스템 구축.

### 구현

- Map Manager
- Map ID
- Map Prefab Registry
- EnterPoint
- StageEntryLine
- ForceMovePoint
- ExitPoint
- Map Spawn
- Previous Map Destroy
- Door Controller
- Door Red/Green Light
- Door Loading Animation
- Host NextStage
- 60초 진입 Timer
- 미통과 Player Force Move
- Stage State 기본 구조

`MapReady` ACK 시스템은 만들지 않는다.

### 완료 조건

Host가 시작하면 첫 Map Module이 생성되고 Door가 열린다.

모든 Player가 다음 Map으로 이동할 수 있다.

60초 후 남은 Player는 ForceMovePoint로 이동한다.

이전 Map이 정상적으로 제거된다.

Milestone 완료 후 Stage Transition 테스트 결과를 보고한다.

---

## Milestone 4 — Illusion Gameplay

### 목표

실제 게임의 핵심 플레이 루프 완성.

### 구현

- Question UI
- UI Fold / Expand
- Stage Timer
- Server Time 동기화
- Answer 제출
- Answer State
- CorrectAnswer Data
- Reveal UI
- Score
- Score Ranking
- Reveal 후 10초
- StageCompleted
- NextStage Button 활성화
- EndGame Button 활성화
- Collection 업데이트

Stage 제작:

- Ebbinghaus
- Jastrow
- Müller-Lyer

현재 세 Stage의 정답은 Equal.

단, CorrectAnswer 구조는 확장 가능하게 만든다.

### 완료 조건

2명 이상의 Player가 같은 착시 문제를 보고 각각 Answer를 제출하고, 정답 공개 후 Score가 계산되며 Ranking이 갱신되어야 한다.

3개의 Stage가 동일한 공통 시스템을 사용해야 한다.

Milestone 완료 후 각 Stage의 플레이 테스트 결과를 보고한다.

---

## Milestone 5 — Result, Replay & Network Edge Cases

### 목표

처음부터 끝까지 한 판을 완주할 수 있는 Demo 완성.

### 구현

- EndGame Door
- Portal/VFX Trigger
- Final Result
- Host Replay / Quit
- Client Waiting UI
- Client Leave
- Replay 시 Lobby 복귀
- Quit 시 Main Menu
- Client Disconnect 처리
- 3분 Reconnect State
- Reconnect Token/ID
- Player Data 복구
- 현재 Map 복구
- 현재 Stage State 합류
- Reconnect Timeout
- Host Disconnect Panel
- 중복 Network 요청 보호
- 전체 Flow 테스트
- 주요 Bug 수정

### 완료 조건

다음 전체 흐름이 한 번에 가능해야 한다.

```text
Main Menu
→ Create Room
→ Client Join
→ Lobby
→ Host Start
→ Stage 1
→ Stage 2
→ Stage 3 또는 End Game
→ Result
→ Replay 또는 Quit
```

또한 Client Disconnect/Reconnect와 Host Disconnect의 기본 예외 처리가 동작해야 한다.

---

# 최종 통합 테스트

최소 다음 테스트를 수행한다.

- 1 Player Host Test
- 2 Player Test
- 가능하면 4 Player Test
- Wrong Answer Test
- Timeout Test
- StageEntry 60초 Timeout Test
- Client Disconnect Test
- 3분 이내 Reconnect Test
- Reconnect Timeout Test
- Host Disconnect Test
- Replay Test
- Client Leave During Result Test
- Collection Test
- Settings Persistence Test

---

# Codex 완료 보고 형식

각 Milestone 완료 후 아래 형식으로 사용자에게 보고한다.

## 구현 완료

실제로 구현한 기능.

## 주요 변경 파일

생성 또는 수정한 주요 Script / Prefab / Scene.

## 테스트 결과

직접 확인한 기능과 테스트 방법.

## 자체적으로 판단한 부분

명세서에 없어서 구현 과정에서 결정한 사항.

## 조사한 내용

Unity / Network API 또는 외부 자료를 조사해서 결정한 사항.

가능하면 공식 문서를 우선한다.

## 명세서와 다른 부분

기술적인 이유 등으로 요구사항과 다르게 구현한 것이 있다면 반드시 설명한다.

## 알려진 문제

현재 남아 있는 Bug / 제약.

## 다음 단계

다음 Milestone에서 진행해야 할 작업.

---

# 최우선 원칙

이번 프로젝트는 7일 내 데모 제작이 목표다.

따라서 다음 원칙을 따른다.

1. 작동하는 단순한 구조를 우선한다.
2. 필요 이상의 시스템을 만들지 않는다.
3. 기존 시스템을 최대한 재사용한다.
4. 게임 진행에 중요한 정보는 Server가 책임진다.
5. 시간은 Server Time을 기준으로 한다.
6. Player Movement는 Local Authority를 사용한다.
7. Reconnect에 필요한 정보는 지속 가능한 Server State로 보존한다.
8. 일회성 요청과 연출은 RPC/Event를 사용한다.
9. 새 기능을 추가하기 전에 현재 Milestone의 핵심 Flow가 정상 동작하는지 먼저 확인한다.
10. 각 Milestone은 해당 단계의 핵심 기능이 실제 실행 가능한 상태가 된 후 다음 단계로 진행한다.
