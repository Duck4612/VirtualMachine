; bgt.asm
; Program to demonstrate conditional branching with BGT
; BGT branches if Z register is greater than zero

MVI R1 100		;Load immediate value 100 into R1
MVI R2 50		;Load immediate value 50 into R2
CMP R1 R2		;Compare R1 and R2, result goes to Z register
			;Z = R1 - R2 = 100 - 50 = 50 (greater than zero)
BGT GREATER		;Branch to GREATER if Z > 0 (which it is, Z = 50)
MVI R3 999		;This instruction will be skipped because Z > 0
GREATER MVI R4 200	;Branch target - execution continues here
SWI 0			;Halt

