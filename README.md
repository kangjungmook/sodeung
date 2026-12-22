# 소등 (Lights Out)

노란 창문을 쓸어 끄면 도시가 정전되고, 사람들이 아직 켜진 불빛으로 몰려간다. 새벽이 오면 끈 불만큼 별이 보인다. 그 별로 별자리를 이어 더 센 손으로 다시 밤에 나간다. 동네 열 곳을 모두 끄면 엔딩이다.

## 실행
1. [Godot 4.8 .NET 버전](https://godotengine.org/download)과 [.NET 10 SDK](https://dotnet.microsoft.com/download)를 설치한다.
2. Godot에서 `project.godot`을 가져온다.
3. F5를 누른다.

설치 없이 해보려면 Actions 탭의 최근 실행에서 `Sodeung-windows`를 내려받아 압축을 풀고 `Sodeung.exe`를 연다.

## 조작
| 입력 | 동작 |
|---|---|
| 마우스 움직이기 | 창문 끄기, 길에서는 사람들 휘젓기, 화면 가장자리로 가면 도시 이동 |
| 휠 | 확대, 축소 |
| 오른쪽 클릭, A, D | 도시 돌리기 |
| 1~6 | 그 밤만 쓰는 강화 |
| Q, W, E, R | 필살기 (별자리에서 연다) |
| Esc | 잠시 멈춤, 설정 |
| F3 | 프레임 수 보기 |
| F4 (개발 빌드) | 사람 2만 명 채우기 |

## 웹판
규칙(`core/`)을 그대로 웹용으로 변환해서 폰 브라우저에서도 돈다. 화면은 `web/wwwroot/`에 있고 셰이더, 글, 음악은 스팀판 것을 쓴다.
```
dotnet workload install wasm-tools
pip install fonttools brotli
python tools/make_web.py build/sodeung-web
```
나온 폴더를 Cloudflare Pages에 올리면 된다. 스팀 주소는 `web/wwwroot/config.js`에 넣는다.

## 언어
한국어(원문), 영어, 일본어, 중국어 간체·번체, 스페인어, 프랑스어, 독일어, 포르투갈어(브라질), 러시아어.
한국어 말고는 AI가 옮긴 초안이라 출시 전에 원어민 검수가 필요하다.

## 라이선스
- 글꼴: IBM Plex Sans KR, Black Han Sans, Noto Sans(쓰는 글자만 담음) (SIL OFL, `fonts/OFL-*.txt`)
- `.claude/skills/`: gamedev-skills/awesome-gamedev-agent-skills (Apache 2.0)
- 음악과 효과음: `tools/make_music.py`와 `src/Sfx.cs`가 코드로 만든 것
- 그 밖의 코드와 그림: 모든 권리 보유
