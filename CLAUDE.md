# SteamFirlstGame 프로젝트 규칙

## Git 동기화 (회사·집 PC 번갈아 작업)
- 원격: https://github.com/Kimhyogyeom/SteamFirlstGame.git (브랜치 `main`)
- **작업 시작 전**: `git pull --rebase` 로 다른 PC에서 올린 내용을 먼저 받는다. 충돌이 나면 멈추고 사용자에게 알린다.
- **작업이 끝날 때마다**: 묻지 않고 바로 `git add -A` → 커밋(한국어로 무엇을 했는지 한 줄) → `git push`. (사용자가 상시 허락함)
- Unity 씬·프리팹은 저장(Ctrl+S / MCP save)한 뒤 커밋한다. 저장 안 한 변경은 올라가지 않는다.
- 100MB 넘는 파일은 GitHub에 못 올린다. 큰 파일이 생기면 커밋 전에 알린다.
