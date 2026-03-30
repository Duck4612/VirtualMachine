; mov.asm
; Simple program to move a value between registers
; Result: R1 = 1024

; Load immediate value 1024 into R2
MVI R2 1024

; Move R2 to R1
MOV R1 R2
SWI 0			;Halt