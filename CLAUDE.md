# 소등 (Lights Out)

도시의 불을 쓸어 끄는 솔플 인크리멘털 게임. Godot 4.8 .NET, C#(.NET 10), 스팀 PC 출시가 목표.
사용자에게는 한국어로 짧게 답한다. 모르면 모른다고 한다.

## 바꾸지 않는 원칙
- 한국 만화책 같은 흑백이다. 색은 먹색, 종이색, 노란색 셋뿐이다. 노란색은 불빛과 "할 수 있음"에만 쓴다.
- 핵심 동작은 "쓸기" 하나다. 새 기능은 이 동작을 더 짜릿하게 하거나 방해하는 것이어야 한다.
- 사람이 많을수록 재밌다. 2만 명에서 60프레임을 지킨다.
- 다른 게임이 떠오르면 안 된다. 지키는 것: 서울 골목(옥상 물탱크, 세로 간판, 옥탑방), 롱패딩 입은 사람들, 스크린톤 그늘, 비스듬한 카메라, 두꺼비집 스위치, 폭발 말풍선. 쓰지 않는 것: 검은 막대 인간, 둥근 흰 막대와 동그란 아이콘 버튼, 회전문, 돌리기.
- 엔딩은 언제나 내 방 불빛 하나다. 별 없이는 첫 동네도 끝낼 수 없고, 엔딩까지 환생이 30~60번 걸려야 한다. 숫자를 고치면 테스트의 `Campaign` 기록을 읽고 판단한다.

## 구조
- `core/`: 규칙과 군중. Godot을 절대 참조하지 않는다. 숫자는 `Balance.cs`(밤, 동네)와 `Constellation.cs`(별 25개)에만 둔다.
- `src/`: Godot 화면, 소리, 입력. 규칙을 계산하지 않고 `Game.Events`를 받아 연출한다.
- `shaders/`: 그림 전부. 인스턴스 행렬 12칸을 데이터로 쓰므로 `CityView.cs`의 `Set`과 짝을 맞춘다.
- `web/`: 웹판. `Bridge.cs`가 `core/`를 그대로 쓰므로 규칙은 고칠 필요가 없다. 새 화면 요소를 넣으면 `web/wwwroot/main.js`에도 넣는다.
- `audio/`: `tools/make_music.py`가 만든 음악 줄기. 직접 고치지 않는다.
- `translations/text.csv`: 화면 글자. 코드에 직접 쓰지 않는다. 한국어가 원문이고 열 개 언어를 모두 채운다. 고친 뒤 `tools/make_fonts.py`를 다시 실행해야 새 글자가 보인다.

## 스킬 (`.claude/skills/`)
화면 `godot-ui-control`, 그림 `godot-shaders`·`game-visuals`, 손맛 `game-feel`, 소리 `audio-design`·`godot-audio`,
저장 `save-systems`, 속도 `performance-optimization`, C# `godot-csharp`, 빌드 `godot-export`, 스팀 `steam-publish`

## 끝났다고 말하기 전에
```
dotnet test tests -c Release
dotnet build Sodeung.csproj
godot --headless --path . --import
godot --path . --fixed-fps 30 -- --autoplay=사진을_저장할_폴더
```
마지막 명령은 첫 밤, 다섯 번째 동네, 엔딩을 차례로 플레이하며 사진을 남긴다. `--act=1`, `--act=2`로 뒤쪽부터 시작할 수 있다. 뒤에 `--languages`를 붙이면 열 개 언어의 화면을 찍는다. 사진을 직접 보고 판단한다.
저장 형식을 바꾸면 `Settings.Version`을 올린다. 출시 뒤에는 예전 저장을 읽는 코드도 남긴다.
