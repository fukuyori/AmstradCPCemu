# AmstradCPCemu

アムストラッド CPC 464・664・6128 のエミュレーター。[FORTH/Sigma](https://github.com/fukuyori/ForthSigma)（0.15.2 以降の全部入り）の Forth で書いている。作っている途中で、計画は [docs/PLAN.md](docs/PLAN.md)。[English](README.md)

7段階のうち段階1〜6が済んだ：本体が起動して BASIC が動き、画面を描き、音を出し、テープ・スナップショット・ZIP を読み、AMSDOS がディスクを読み書きし、窓で音・キー・ゲームパッドとともに遊べる。段階7（確かめと文書）を進めている：14本のゲームがタイトルかゲームの画面まで進み、Apple M5 で1画面が 3.9〜4.9 ms（実機は 20 ms）。リポジトリの一番上から：

```
sigma emu/cpc/play.fs game.dsk
sigma emu/cpc/play.fs --464 game.cdt
sigma emu/cpc/tests/run.fs
sigma emu/cpc/tests/run-play.fs
sigma emu/cpc/tests/boot.fs --6128 200 screen.ppm
sigma emu/cpc/bench/speed.fs game.dsk
```

SAVESYS で単独の実行ファイルを作るには次のようにする。できるのは `dist/cpc`（Windows では `dist/cpc.exe`）。7つの ROM を中に持つので、ほかのファイルなしで動く。動くのは、作った sigma と同じ OS と CPU の上だけ。

```
sigma scripts/build-exe.fs [FILE]
dist/cpc game.dsk
```

キー・オプション・本体の説明：[docs/emu/cpc](docs/emu/cpc/README.ja.md)（F2 止める、F5 電源を入れ直す、F6 次のディスクやテープ、F9 速く進める、Esc 終わり。ジョイスティックはテンキーとゲームパッド）。`emu/z80` の Z80 は ForthSigma（`90aa028`、SG-1000M3emu 経由）から写し、CPC のために小さな追加を2つした：[docs/emu/z80](docs/emu/z80/README.ja.md)。

Amstrad の ROM（OS、BASIC、AMSDOS）は、エミュレーターで使うことについての Amstrad の許可により同梱している：[THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。ゲームは含めない。MIT License（ROM には及ばない）。
