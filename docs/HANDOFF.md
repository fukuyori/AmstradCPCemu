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
