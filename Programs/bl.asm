; bl.asm
; Program to demonstrate branch and link with BL
; BL saves the return address (PC+6) in R5 and jumps to a subroutine

MVI R1 10		;Load immediate value 10 into R1
BL SUBROUTINE		;Branch and link to SUBROUTINE label
			;This saves the return address in R5
MVI R3 30		;Execution continues here after returning from subroutine
			;Load value 30 into R3
B END


SUBROUTINE MVI R2 20	;Subroutine
BX R5			;Return from subroutine by branching to address in R5
END MVI R4 40		;End label
SWI 0			;Halt
