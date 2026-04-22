InOutMutex .STRING InOut
IMutex .STRING IMutex

InKey .STRING In
OutKey .STRING Out
BufferKey .STRING Buffer
IKey .STRING I
NKey .STRING N


InAdr .WORD
OutAdr .WORD
BufferAdr .WORD
IAdr .WORD
NAdr .WORD

Buffersize .WORD 24

Link .WORD
LastProduced .WORD



;;;;;;CODE SECTION;;;;;;;;

ADR R0 InOutMutex	;get mutex key
SWI 11 			;initialize mutex
SWI 12			;lock mutex while finishing ipc object initialization

ADR R0 IMutex
SWI 11

MVI R1 4		;in and out are 4 bytes (for an int)
ADR R2 InAdr		;get address to store In shared memory region address
ADR R0 InKey		;get In key
SWI 20			;create In shm 
STR R0 R2		;store In address at InAdr
LDR R2 R2		;dereference shm address
MVI R1 0		;initialization value for shm
STR R1 R2		;store initialization value

MVI R1 4		;in and out are 4 bytes (for an int)
ADR R2 OutAdr		;same as above except for out
ADR R0 OutKey
SWI 20
STR R0 R2
LDR R2 R2		;dereference shm address
MVI R1 0		;initialization value for shm
STR R1 R2		;store initialization value

MVI R1 4
ADR R2 IAdr		;same as above except for I
ADR R0 IKey		
SWI 20			
STR R0 R2		
LDR R2 R2		;dereference shm address
MVI R1 1		;initialization value for shm
STR R1 R2		;store initialization value

MVI R1 4
ADR R2 NAdr		;same as above except for N
ADR R0 NKey		
SWI 20			
STR R0 R2		
LDR R2 R2		;dereference shm address
MVI R1 30		;initialization value for shm
STR R1 R2		;store initialization value

ADR R1 Buffersize	;get buffer size
LDR R1 R1		
ADR R2 BufferAdr	;same as above except for Buffer
ADR R0 BufferKey
SWI 20
STR R0 R2
		;;; buffer doesn't need init for values because writing a produced value will always happen before reading a consume value

ADR R0 InOutMutex	;get mutex key
SWI 13			;unlock mutex 

SWI 1

Produce	
	ADR R0 IMutex
	SWI 12	

	ADR R3 IAdr
	LDR R3 R3
	LDR R4 R3	;R4 = I

	MVI R5 1	;increment I in shm
	ADD R5 R5 R4
	STR R5 R3	
	SWI 35

	ADR R0 IMutex
	SWI 13

	ADR R5 NAdr
	LDR R5 R5
	LDR R5 R5

	CMP R5 R4
	BEQ Cleanup

	MVI R1 1	;R1 = increment value
	MVI R2 0	;R2 = total running sum
	MVI R3 1	;R3 = current summand (between 1 and i)

ProduceLoop
	ADD R2 R2 R3	;R2 += R3
	CMP R4 R3	;summing is finished if R3 = I
	ADD R3 R3 R1	;R3 += 1
	BNE ProduceLoop

	ADR R3 LastProduced	;store last produced (R2) at LastProduced address (R3)
	STR R2 R3

CompareInAndOut
	ADR R2 InAdr	;R2 = In
	LDR R2 R2		
	LDR R2 R2		
	ADR R3 OutAdr	;R3 = Out
	LDR R3 R3
	LDR R3 R3			
	ADR R4 Buffersize	;R4 = Buffersize
	LDR R4 R4
	ADD R5 R2 R1	;R5 = In + 4

	CMP R5 R4
	BLT NotTooBig
	SUB R5 R5 R4
NotTooBig
	CMP R5 R3	;while ((In + 4) % Buffersize) != Out), branch
	BEQ CompareInAndOut	

	ADR R0 InOutMutex
	SWI 12

	ADR R2 InAdr	;R2 = In
	LDR R2 R2		
	LDR R2 R2		
	ADR R3 OutAdr	;R3 = Out
	LDR R3 R3
	LDR R3 R3			
	MVI R1 4
	ADD R5 R2 R1	;R5 = In + 4
	
	CMP R5 R4
	BLT NotTooBig2
	SUB R5 R5 R4
NotTooBig2
	CMP R5 R3	;while ((In + 4) % Buffersize) != Out), branch
	BEQ Release

	ADR R3 LastProduced	;R3 = last produced value
	LDR R3 R3

	ADR R4 BufferAdr	;R4 = Buffer base address + In
	LDR R4 R4		
	ADD R4 R4 R2

	STR R3 R4		;store last produced value (R3) at Buffer base addres + In (R4)

	ADR R2 InAdr		;R2 = In address
	LDR R2 R2
	STR R5 R2		;store In + 1 mod buffersize (R5) at In address (R2)

Release
	ADR R0 InOutMutex
	SWI 13
	B Produce

Cleanup
	
	ADR R0 InKey
	SWI 23
	ADR R0 OutKey
	SWI 23
	ADR R0 IKey
	SWI 23
	ADR R0 NKey
	SWI 23
	ADR R0 BufferKey
	SWI 23
	ADR R0 InOutMutex
	SWI 14
	ADR R0 IMutex
	SWI 14
	SWI 0