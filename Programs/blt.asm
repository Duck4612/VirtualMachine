; blt.asm
; Program to demonstrate conditional branching with BLT
; BLT branches if Z register is less than zero

MVI R1 50		;Load immediate value 50 into R1
MVI R2 100		; Load immediate value 100 into R2
CMP R1 R2		; Compare R1 and R2, result goes to Z register
			; Z = R1 - R2 = 50 - 100 = -50 (less than zero)
BLT LESS		; Branch to LESS if Z < 0 (which it is, Z = -50)
MVI R3 999		; This instruction will be skipped because Z < 0
LESS MVI R4 200		; Branch target - execution continues here
SWI 0			;Halt
