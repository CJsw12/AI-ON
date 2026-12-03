# 시연장 워치 연결 인계

이 문서는 에이전트가 기존 Heart Stream 워치를 AI-ON PC에 연결할 때 사용한다. 자동 연결 기능은 개발 중이므로 아래는 현재 확인된 ADB 기반 절차다. 사람에게 워치 조작과 심박 권한 허용을 요청하고, 심박·움직임 데이터는 건강 정보이므로 채팅이나 Git에 올리지 않는다.

## 사전 확인

- Wear OS 3 이상 워치와 PC를 같은 로컬 Wi-Fi에 연결한다. 게스트망/AP 격리, VPN, 방화벽 정책을 확인한다. 학교·관리 PC 정책을 우회하지 않는다.
- 워치에 `Heart Stream` 앱이 설치돼 있어야 한다. PC에 Android SDK Platform Tools의 `adb`가 필요하다. 예: `$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe"`.
- `ipconfig`에서 워치와 통신하는 PC 어댑터의 IPv4 주소를 확인한다. 워치 주소가 아니라 **PC 주소**를 앱의 목적지로 사용한다.
- 워치에서 설정 → 개발자 옵션 → 무선 디버깅을 켜고 페어링 정보를 표시한다. 메뉴 이름과 표시 방식은 기종·버전에 따라 다를 수 있다. 페어링 코드와 포트는 이 화면에서 확인한다.

## 연결

1. PC PowerShell에서 `& $adb pair <워치IP:페어링포트>`를 실행하고 워치의 페어링 코드를 입력한다. 페어링 포트와 연결 포트는 다를 수 있다.
2. `& $adb connect <워치IP:연결포트>` 후 `& $adb devices`에서 대상이 `device`인지 확인한다. 기기가 여럿이면 이후 명령에 `-s <워치IP:연결포트>`를 붙인다.
3. 앱이 없으면 준비된 APK를 `& $adb -s <대상> install -r <app-debug.apk 경로>`로 설치한다. 이 저장소에서 빌드하려면 `Tools/WearOS/HeartRateStreamer/`에서 Android SDK와 JDK 설정 후 `gradlew.bat testDebugUnitTest assembleDebug`를 실행한다.
4. `& $adb -s <대상> shell am start -n kr.aion.heartstream/.MainActivity --es host <PC-IPv4> --ei port 11126`으로 목적지를 설정하고 앱을 연다. 워치에서 심박 권한을 허용하고 **시작**을 누른다.
5. PC에서 Unity Play 또는 게임을 시작한다. 워치가 패킷을 보내면 화면 오른쪽 아래에 심박 HUD가 표시된다. 워치를 실제로 착용하고 심박 값이 들어오는지 확인한다. 게임의 심박 수신 포트는 UDP 11126이다.

## 문제가 생기면

- `unauthorized`면 워치의 무선 디버깅 승인과 페어링을 다시 확인한다. 주소·포트가 바뀌었다면 다시 연결한다.
- 앱에 `PC 주소를 설정하세요`가 보이면 4단계의 `host`가 PC IPv4인지 확인한다. PC 주소가 바뀌면 명령을 다시 실행한다.
- 수신이 안 되면 워치와 PC가 같은 망인지, 워치 앱이 시작됐는지, UDP 11126 인바운드가 허용되는지 확인한다. 방화벽 전체를 끄지 않는다. 정책 변경이 필요하면 관리자에게 요청한다.
- 워치 없이 PC 수신만 점검할 때 `powershell -NoProfile -ExecutionPolicy Bypass -File Tools/WearOS/Send-FakeHeartRate.ps1 -Pattern ramp`를 사용할 수 있다. 가짜 값이므로 실제 워치 연결 성공으로 보고하지 않는다.
- 실기 검증 결과와 시각, 오류 내용만 공유한다. `Logs/WatchSensors/`의 패킷과 심박·관절 등 참여자 데이터는 공유하지 않는다.

기존 코드와 절차를 바탕으로 작성했으며, 이 문서 작성 시점에 워치 실기 연결은 재검증하지 않았다.
