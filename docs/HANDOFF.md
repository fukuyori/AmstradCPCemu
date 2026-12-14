# 引継ぎ

- 計画：[PLAN.md](PLAN.md)（利用者が承認、2026-12-14。決めたこと1・2・3・8・10 は利用者が選び、4〜7・9 はおすすめのとおり）。tque は親 1865、段階1〜7 は 2100〜2106。
- 進め方は SG-1000M3emu・GAMEBOYemu と同じ：報告は日本語、段階ごとに codex の読取り専用レビュー（`.work/<tque>/review/`）、tque は確かめたらすぐ `tque done`。段階（tque のタスク）が終わった時に commit・push する（決めたこと8）。
- 実行体：`/usr/local/bin/sigma`（0.15.2）。このリポジトリの一番上から動かす。
- 部品は SG-1000M3emu（`/Users/fuk/source/forth/SG-1000M3emu`）から写す。ForthSigma（`/Users/fuk/source/zig/ForthSigma/`）は仕様の確認と参照にだけ読み、中は変えない。ほかのエミュレーターのソースは読まない。
- origin は https://github.com/fukuyori/AmstradCPCemu.git。
- ROM：`emu/cpc/roms` に7つ（CPCWiki の ROM List のもの、利用者が `roms/` に落としたものと SHA256 を照らし合わせた）。`roms/` は `.gitignore` 済み（利用者のゲームと元の ROM の置き場所）。
- 資料：CPCWiki はこの作業の道具では読めない（直接は 403、web-fetch も 403、Wayback の写しを取るのは許可されなかった）。必要なページは利用者に貼ってもらう（ROM List はそうした）。cpctech と grimware のサイトはもうない。

## 今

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
