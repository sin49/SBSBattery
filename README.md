# BattaBatta (2D/3D 하이브리드 액션 플랫포머)

## 개요
2D와 3D 시점을 오가는 기믹이 특징인 플랫포머입니다. 2024 지스타(G-Star)에 출품했고, 2025년 [Google Play](https://play.google.com/store/apps/details?id=com.sbsgamedaegu.com.TeamBattery.BattaBatta)와 [Steam](https://store.steampowered.com/app/3779600)에 출시했습니다.
팀 프로젝트에서 메인 클라이언트 프로그래머를 맡아 시점 전환, 플레이어 폼, 적 데이터 툴을 구현했습니다.

- Engine/Language: Unity, C#
- 사용 기술: Coroutine, C# event/Action, Custom Editor, Scriptable Object, Cinemachine, Post-Processing
- 플랫폼: Android (Google Play), Windows (Steam)

## 주요 코드

| 구분 | 파일 | 내용 |
| :--- | :--- | :--- |
| **시점 전환** | [`PlayerHandler.cs`](./Assets/ScriptsFolder/Character/PlayerHandler.cs) `ChangeDimension` | 2D/3D 전환 순서 제어. 3D로 갈 때는 이벤트 후 카메라 회전, 2D로 갈 때는 카메라 회전 후 이벤트. 전환 중에는 `Changing`으로 입력을 잠금 |
| **플레이어 폼** | 같은 파일 `CreateModelByCurrentType` | 변신 폼 모델을 `Dictionary`에 캐시해 두고, 다시 쓸 때는 새로 만들지 않고 재활성화 |
| **충돌 보정** | [`Platform2DFixer.cs`](./Assets/ScriptsFolder/Platform2DFixer.cs) | 2D 전환 시 플레이어의 Z값을 발판 깊이에 맞춰, 화면에서는 발판 위인데 실제로는 빠지는 문제를 막음 |
| **적 데이터 툴** | [`EnemySpawnerEditor.cs`](./Assets/editor/EnemySpawnerEditor.cs), [`EnemySpawner.cs`](./Assets/EnemySpawner.cs) | 기획자가 Inspector에서 적 ID로 스탯을 불러와 고치고 CSV로 저장하는 Custom Editor |
| **연출 툴** | [`shmCreaterEditor.cs`](./Assets/editor/shmCreaterEditor.cs) | 기획·아트가 포스트 프로세싱을 조정할 수 있는 Custom Editor |
| **적 행동** | [`EnemyAction.cs`](./Assets/ScriptsFolder/EnemyAction.cs) | 추상 클래스 + 행동 시작/종료 이벤트로 적 행동을 공통 구조로 묶음 |

## 알고 있는 한계
- 전환 도중 예외가 나거나 코루틴이 중단되면 `Changing`이 풀리지 않습니다.
- 적 데이터 툴은 불러올 때는 행 순서로, 저장할 때는 ID로 찾습니다. 행 순서와 ID가 어긋나면 다른 적을 불러올 수 있습니다.
