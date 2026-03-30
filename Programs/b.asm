; b.asm
; Program to demonstrate unconditional branching with B
; This will jump over the instruction that loads 999 into R2

MVI R1 100		;Load immediate value 100 into R1
B SKIP			;Unconditionally branch to SKIP label
MVI R2 999		;This instruction will be skipped and never executed
SKIP MVI R3 200		;Branch target - execution continues here
SWI 0			;Halt
