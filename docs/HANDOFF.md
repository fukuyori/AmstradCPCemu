# 引継ぎ

## 2027-01-01　高速化 #4522 の再開地点

#4534 の測定と判定は終了。[高速化計画](PERFORMANCE.md) に結果を記録した。記録ファイルは `.work/4534/quick.json`。4本とも実機比2.5倍以上で、暫定基準からの悪化はない。追加の高速化はここで止める。

1. `git status -sb`、`git log --oneline -3` と tque で現在地を確認する。コミット・プッシュはレモンの明示指示を受けて行う。リモートとの一致を確認後、#4534 と親 #4530 を完了する。
2. #4536〜#4538 と親 #4535 は段階1で目標に達したため見送りと記録し、依存順に完了する。tque の更新はメイン担当のみ。進捗は auto。
3. #4539 の #4540 で開始版と最終版を比較する。独立モデルの比較は以前並列実行でメモリ不足が起きたため直列で行う。
4. #4541 はレモンの速度測定開始指示を待つ。「すすめて」だけでは測定を始めない。測定後の続行指示で #4542 の採否を記録する。

### 完了した作業

[高速化計画](PERFORMANCE.md) の段階1（#4530）。下表は R-Type 固定区間の各3回の中央値。4本の判定には最終行の実装を使用した。

| 完了 | 変更 | コミット | ms/画面 | 実機比 |
|---|---|---|---:|---:|
| #4531 | 描画行と表示条件の再利用 | `b7970e4` | 6.702 | 2.98倍 |
| #4532 | 同色書き込み時の色表の再利用 | `8690b7b` | 6.046 | 3.30倍 |
| #4533 | AYの周期をレジスター更新時に計算 | `c71c920` | 5.736 | 3.48倍 |

#4533 の測定記録は `.work/4533/quick.json`。暫定基準比で25.17%短縮。#4532 との差5.13%は基準測定のばらつき5.33%以内。過去の動作検証は `tque show 4533` を参照。独立モデルとの並列比較でメモリ不足が発生した際は、残りのケースを直列で実行して一致を確認した。

### #4541 の測定手順（Windows）

1. リポジトリのルートで `git status -sb`、`git log --oneline -3`、`tque show 4541` を確認。番号・名前・終了予定時刻を伝える。所要時間の目安は3〜4分。重い作業と並行しない。
2. 基準記録と入力はローカルにある。Windows、Sigma 0.15.10、論理CPU 12、CPC 6128、CRTC型1で、起動後2,000画面に続く600画面を各3回測る。PowerShellで次を実行する。既存の出力は上書きしない。

```powershell
$proc = Get-Process -Id $PID
$previous = $proc.ProcessorAffinity
try {
    $proc.ProcessorAffinity = 4096
    python emu/cpc/bench/quick.py --baseline .work/4528/cpu12/pairs.json --out .work/4541/quick.json --all
    if ($LASTEXITCODE -ne 0) { throw 'Benchmark failed' }
} finally {
    $proc.ProcessorAffinity = $previous
}
```

3. 各タイトルの中央値、実機比、基準からの変化率、終了PC、所要時間を報告し、**その場で停止する**。異常終了時も原因と取得できた範囲を報告して止める。再測定・文書更新・tque操作・コミットは続けて行わない。

| タイトル | 暫定基準 ms/画面 | 終了PC（16進） |
|---|---:|---|
| Advanced Pinball Simulator | 6.325 | 15BE |
| Alien 8 | 7.660 | 2ECA |
| R-Type | 7.666 | 37A2 |
| Zollowers | 7.620 | BF77 |

---

## 旧環境での開発記録（#1865）

- 計画：[PLAN.md](PLAN.md)（利用者が承認、2026-12-14。決めたこと1・2・3・8・10 は利用者が選び、4〜7・9 はおすすめのとおり）。tque は親 1865、段階1〜7 は 2100〜2106。
- 進め方は SG-1000M3emu・GAMEBOYemu と同じ：報告は日本語、段階ごとに codex の読取り専用レビュー（`.work/<tque>/review/`）、tque は確かめたらすぐ `tque done`。段階（tque のタスク）が終わった時に commit・push する（決めたこと8）。
- 実行体：`/usr/local/bin/sigma`（0.15.2）。このリポジトリの一番上から動かす。
- 部品は SG-1000M3emu（`/Users/fuk/source/forth/SG-1000M3emu`）から写す。ForthSigma（`/Users/fuk/source/zig/ForthSigma/`）は仕様の確認と参照にだけ読み、中は変えない。ほかのエミュレーターのソースは読まない。
- origin は https://github.com/fukuyori/AmstradCPCemu.git。
- ROM：`emu/cpc/roms` に7つ（CPCWiki の ROM List のもの、利用者が `roms/` に落としたものと SHA256 を照らし合わせた）。`roms/` は `.gitignore` 済み（利用者のゲームと元の ROM の置き場所）。
- tque のタスクのファイルは直接開かない。`tque` のコマンドだけを使う。
- 30分を超えそうな作業は、先に子タスクに分ける。並べて進められるタスクには [P] を付け、サブエージェントに任せる。
- 資料：CPCWiki はこの作業の道具では読めない（直接は 403、web-fetch も 403、Wayback の写しを取るのは許可されなかった）。必要なページは利用者に貼ってもらう（ROM List はそうした）。cpctech と grimware のサイトはもうない。

### 当時の実装状況

- 段階1（2100）：`emu/cpc/cpc.fs`（語彙 `CPC`：メモリー、ROM、6128 の切り替え、ゲートアレイと割り込み、8255、AY のレジスター、キーボード、ポート、CPU の待ち、`MACHINE-START`・`RUN-TO`・`FRAME`）、`emu/cpc/crtc.fs`（6845 のカウンターと同期）。`emu/z80` と `emu/6502/bus.fs` は SG-1000M3emu の `dc5357c` から写し、`cpu.fs` に2つ足した：`CONTEND-PAGES` の印 2（メモリーのサイクルだけ待つ）と `ACK-XT`（割り込みの受け付け）。説明書は `docs/emu/cpc` と `docs/emu/z80`。
  - 試験：`emu/cpc/tests/run.fs` 124件 失敗0（65 命令の NOP、割り込みの時刻、ROM と切り替え、8255、464 で `print 67-25` → 42、`print himem` が 664・6128 で 42619・464 で 43903）。`emu/cpc/tests/boot.fs` で3機種とも `Ready` の画面。Z80 の `run.fs` 61件、公開データ3ファイル 3,000件 一致（データは `.work/z80/v1`）。
  - 決めたこと（資料で確かめていない、段階7で試験プログラムで確かめる）：説明書の「Decided here」。待ちはゲートアレイが 4 で割って 1 余る T を通す、割り込みの受け付けは IM 1 で 5 NOP、ポートは I/O の 2 T 目、電源を入れた時の状態、CRTC の読み出し。
  - codex のレビュー（`.work/2100/review/`）：指摘なし。試験の足りない所として挙がった CRTC の縦の調整と MA の進み方の試験を足した。
  - 速さの目安（測るのは段階7）：起動の150画面が約 0.35 秒。
- 段階2（2101）：`emu/cpc/cpc.fs` に画面（`PICTURE` 768×272、ゲートアレイが CRTC の各文字を描く `DRAW-CHARACTER`、モニターの位置 `BEAM-X`・`BEAM-Y`、バイトから色への表 `COLOURED`）、`crtc.fs` に `DRAW` と型1・型0 の違い（型1 は文字の行0 の各行で R12・R13、型0 は R8 で画面を消す）。`RAISED`（割り込みを知らせる、試験用）と `ACKNOWLEDGED`。
  - 試験：`emu/cpc/tests/compare_cpc.py`（`cpc_model.py` が Python のモデル、`replay.fs` が Forth の側）。CPU なしで、でたらめなポートの読み書き。種1〜3（40本×4画面）と種7（48本×20画面）で違い0。わざと入れた誤り25個は全部見つかる（`.work/2101/faults.py`、リポジトリにはない）。初めは3個を見逃したので、垂直同期の時の数を 30〜33 にする静かな場面、R1 ≥ R0、水平同期の幅 15 を足した。`run.fs` 142件（CPU が縁に作る色の帯、手で求めた値でのモード 0・1・2 のドットと画面の位置を足した）。
  - 決めたこと（資料なし）：書き換えは次の文字から、同期の間は黒、モニターの位置（14 µs、36 行）と同期のない時の時間（68 µs、320 行）。説明書の「Decided here」。
  - 速さの目安：6128 の500画面が約 1.8 秒（1画面 3.5 ms）。
  - codex レビュー（`.work/2101/review`）：帯の試験の確かめ方が弱い（直した）、モデルのドットと番地の式が Forth と同じで独立でない（手で求めた値の試験を足した）。ほかに誤りなし。
- 段階3（2102）：`emu/cpc/ay.fs`（AY の音。ForthSigma の `include/zx-spectrum-audio.fs` の作りにならう。1 MHz、8 µs ごとの歩、48 kHz ステレオ、`FRAME` の後 `SAMPLES`・`SAMPLE#`）。AY のレジスターは cpc.fs から ay.fs に移した。
  - 試験：`emu/cpc/tests/compare_ay.py`（`ay_model.py` は 1 MHz の時計を数える独立のモデル、`replay_ay.fs` が Forth の側）。種1〜3（24本×2秒）違い0。わざと入れた誤り19個は全部見つかる（`.work/2102/faults.py`）。初め「音程 0 を 1 にしない」を見逃したが、周期 0 と 1 は同じ動きになるので誤りではなかった（差し替えた）。「R13 で追いつかない」は replay が先に追いついていたので隠れていた（replay を直した）。`run.fs` 153件（手で求めた値の音：標本の数、625 Hz、25.6 ms の傾き、レベル、ステレオ、ノイズ）。
  - 速さの目安：6128 の500画面が約 2.2 秒（1画面 4.5 ms、音で約 1 ms 増えた）。
  - codex レビュー（`.work/2102/review`）：誤りなし。
- 段階4（2103）：`emu/cpc/tape.fs`（.cdt → パルスの並び、モーターと PLAY の間ポート B ビット7、3.5 MHz の 8 T = CPC の 7 T、録音）、`snapshot.fs`（.sna 版 1〜3 を読み、版 2 を書く）、`media.fs`（`LOAD-MEDIA`：.cdt・.sna・その1つだけの .zip。SG-1000 の cartridge.fs と同じ作り）。
  - 試験：`run.fs` 203件。手で求めたパルスの並び、テープの往復（464 の `save"t"` → .cdt → `run"` で 42）、スナップショット（手作りの版 1、詰めた版 3、6128 の往復）、ファイル（試験が zip を作る）。往復の試験が本当にデータを見ているかは、.work で辺を4つずらすと「Read error a」になることで確かめた（1つずらすだけでは、CPC の読み込みはビット全体の長さを測るので通ってしまう）。
  - ゲームの .cdt・.sna・.dsk は手元にない（roms/ はシステムの ROM だけ）。段階7 で利用者に頼む。
  - codex レビュー（`.work/2103/review`）：使うビット 0 を 8 に、版 3 のチャンクの終わりで切れた $E5 の並びを誤りに、ファイルの読み足りないのを誤りに（直して試験を足した）。繰り返しの指摘は誤り（$24 の次のブロックに戻っている）。
- 段階5（2104）：`emu/cpc/fdc.fs`（µPD765A、ドライブ2台、.dsk 標準と拡張、写しへの書き込み）。664・6128 だけ（464 はポートが $FF）。`media.fs` に .dsk（ドライブ A）。
  - 試験：`run.fs` 266件。ポートを通したコマンド、拡張形式の .dsk、AMSDOS の往復（試験が作る空の DATA ディスクに `save"t"`、`cat` に `T       .BAS` と 177K free、ディレクトリーのセクター、`run"t"` で 42）。
  - 名前の衝突：`FIND`（標準）と `OPCODE`（Z80）を避けて `FIND-SECTOR`・`FDC-CODE` にした。
  - codex レビュー（`.work/2104/review`）：書き込みが 64 KiB の DATA を越えうる（直した：入るだけのセクター、越えたらオーバーラン ST1 $10、試験を足した）。読み込みの指摘は誤り（集めた長さで実行の段階を終えるので結果に進む）。
- 段階6（2105）：`emu/cpc/play.fs`（窓・キー・ゲームパッド・音・速さ・コマンドの行。SG-1000 の play.fs と同じ作りで、HOST- の DEFER を試験が差し替える）。窓は `PICTURE` の各行を2回（768×544）。音は 48 kHz ステレオ（1フレーム4バイト）。電源を入れた後にディスクやテープを読むコマンドを自動で打つ（`--no-run` で打たない。ディレクトリーから `run"名前`、なければ `|cpm` か `cat`。テープは 664・6128 で `|tape` の後 `run"`）。F2 止める、F5 電源、F6 次のファイル、F9 速く進める（1回に8画面、音なし）、Esc 終わり。キーは日本語のキーボードの位置、ジョイスティックはテンキーとゲームパッド。`emu/cpc/tests/try.fs`（窓なしで動かして250画面ごとに報告、PPM）。
  - 試験：`emu/cpc/tests/run-play.fs` 238件（約46秒）。AMSDOS が書いたディスクと 464 が書いたテープを `CPC-PLAY` で、自動で打ったコマンドで読んで動かす（42）。`run.fs` 266件のまま。本物の窓と音で500画面が 10.2 秒（実機の速さ、音の途切れは始めの1回）。
  - 作る途中で見つけた誤り：`POLL` の局所変数 `fast` が変数 `FAST` を隠していた（名前は大文字小文字を区別しない）。F6 で読めなかった時に CATCH の後にスタックが残った。止めている間も打つのが進んだ（画面が動いた時だけ進むようにした）。打つ待ち行列が64で足りなかった（256）。音が尽きた時に目標まで詰めてから画面の音を足していたので、次の画面で待っていた（目標から画面の音を引いた分だけ詰める）。
  - 名前の衝突：`AT`・`DIRECTORY`・`ONCE`（既にある）を避けて `KEY-AT`・`DIRECTORY-AT`・`NOT-TWICE`。
  - codex レビュー（`.work/2105/review`）：指摘なし。
- 段階7（2106）：済み（2026-12-14）。これで段階1〜7 が全部終わった。
  - ゲーム：利用者の `roms/` の14本（リポジトリには入れない）を `emu/cpc/tests/try.fs` で窓なしで3000画面（テープは30000画面）、6128・型1 で動かし、自動で打つコマンドでどれもタイトルかゲームの画面まで進む。ディスク11本：Advanced Pinball Simulator、Afterburner、Alien 8、Alien Highway、Arkanoid（es）、Blade Warrior、Climbit、Lode Runner（fr のクラック版）、Prince of Persia（と fr のクラック版）、R-Type。テープ3本：Aryan（2022）、Galactic Tomb（2018）、Zollowers（2022）。本物の速さで、本体の時間で2〜4分かけて読む。カートリッジ（GX4000・Plus の .bin、Dandanator の .rom）は読めない（「not loaded: the ZIP file must hold exactly one .dsk, .cdt or .sna file」）。
  - 実行ファイル（`2559d0f`）：`sigma scripts/build-exe.fs [FILE]` が SAVESYS で `dist/cpc`（Windows では `dist/cpc.exe`）を作る。7つの ROM を中に持つ（`cpc.fs` の `ROM-GET` は DEFER で、ふだんはファイル、実行ファイルではメモリーから）ので、ほかのファイルなしで動く。使い方の表示は実行ファイルの名前。
  - 速さ（`95d5dca`）：`sigma emu/cpc/bench/speed.fs [オプション] FILE` が2000画面の後、600画面（実機の12秒）を窓なし・音の計算ありで測る。実機の1画面は 19.968 ms。M5 で14本：1画面 3.86〜4.94 ms（Pinball 3.86、Afterburner 4.09、Climbit 4.57、Alien 8 4.75、R-Type 4.86、テープを読む間の Aryan 4.86、Zollowers 4.94）。直す前はテープを読む間 7.7〜10.6 ms（Aryan 10.55、Zollowers 9.09、Galactic Tomb 7.73）だった。縁の色（ペン 16）を書くたびに色の表 `COLOURED`（256バイト × 8ドット）を作り直していたが、縁はその表を使わず、テープを読むプログラムは辺ごとに縁を変える。今は縁に書いても表はそのまま。i7-8700K（Ubuntu 26.04.1）で 8.71〜10.90 ms（M5 の約2.2倍）、Ryzen 7 7700（Windows 11）で 5.98〜7.98 ms（約1.5倍。Arkanoid は初め 9.97 だったが、3回測り直して 7.32〜7.98。Pinball の2回目は 6.52 で、1回ごとに1割ほど違う）。どちらも各1回、sigma 0.15.2、6fda086。ROM は Dropbox/.agent/cpc-roms で渡し、それぞれのセッション（CPCI7・CPCRyzen）が測った。結果は `.work/2106/speed-i7.txt`・`speed-ryzen.txt`。
  - CRTC の型1 の状態レジスター（`0568fab`）：Amstrad Diagnostics v1.3（Noel Llopis、MIT、https://github.com/llopis/amstrad-diagnostics。`.work` から使い、同梱しない）が、状態が $FF を読むので型1 を型2 と言った。ビット5 = 縦の縁を作った。これで CRTC は 01（型1）と 00（型0）。6128 のディスク版で下の RAM、上の RAM、下の ROM、上の ROM が PASSED、ROM は OS 6128 EN、6128 BASIC EN、AMSDOS。464（テープ、本物の速さで読む）で下の RAM と ROM が PASSED、上の RAM は NOT AVAILABLE（正しい）。`run.fs` 271件（状態の3件を足した）。`compare_cpc.py` は状態のポートも読み、種1〜3・7 で違い0、状態にわざと入れた誤りは見つかる。
  - 試験プログラム：Arnold の試験（Kevin Thacker）はサイトがなくなり落とせない。Z80 XCF Flavor（GPL-3）は作ったファイルがない。WinAPE の plustest（Richard Wilson、ライセンスの記載なし）は利用者の許可を得て `.work` だけで使う（`.work/2106/plustest`、画面は `out/`）。命令の時刻（試験5）は全部正しい。割り込みの待ち（試験9）は IM 0 の4つのほか正しい（ディスクが Plus の値 13 を待つ古い版で、新しいソースは普通の CPC で 2 を待つ。エミュレーターは 2）。試験2 で止まった：R0 を HCC より下に書くと `NEXT-HSYNC-END` が今より前の時刻を返し `RUN-TO` が回り続けた。255 を通って数えるように直した（`run.fs` 271件、`0568fab`）。モニターのこと（水平同期への追従が即時、1画面に2回の垂直同期でどちらでも画面の上に戻る）は本物と違いうるが作っていない。
  - 子タスク：2247 ゲーム14本を窓なしで確かめる（済み）、2248 SAVESYS の実行ファイル（済み）、2249 M5 の速さと縁の色の高速化（済み）、2250 CRTC 型1 の状態レジスター（済み）、2251 [P] WinAPE plustest（済み）、2252 i7・Ryzen で速さを測る（済み）、2253 codex レビューとコミット（済み、指摘はコメントと件数の2つ）、2254 利用者が実際のゲームで確かめる（済み：Mac の窓で Alien 8 がゲームパッドと音で動き、Zollowers が F9 で読めて 1 で始まる）、2255 [P] 文書（済み）、2259 plustest 試験2 で止まる誤りを直す（済み）、2264 引数なしで BASIC が始まらない（済み：引数なしは BASIC、ライブラリーは `-e` か NO-PLAY-START）、2270 ゲームの音が出ない？（誤りではなかった：Alien 8 はタイトルでは鳴らない）。

### 当時の候補

- Climbit がゲームパッドで動かなかった（調べていない。誤りかどうか分からない）。
- 計画の範囲の外（「範囲」の「作らない」）：書き込んだディスクを `.dsk` に保存する、途中の状態の保存、CPC Plus・GX4000（ASIC、スプライト、DMA の音、カートリッジ）、増設の機器、60 Hz の本体。手を付けるなら別の計画にする。
- i7・Ryzen の実行ファイル（`scripts/build-exe.fs`）は、それぞれの機械で作る（作った sigma と同じ OS と CPU でだけ動く）。Mac の `dist/cpc` は 2026-12-14 に作り直して `--help` が出ることを確かめた。i7（CPCI7）・Ryzen（CPCRyzen）のセッションには、ROM を Dropbox/.agent/cpc-roms で渡した。
