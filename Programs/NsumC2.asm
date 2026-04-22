
MUTEX .STRING Mutex

InKey .STRING In
OutKey .STRING Out
BufferKey .STRING Buffer

InAdr .WORD
OutAdr .WORD
BufferAdr .WORD

Buffersize .WORD 24

TimesToLoop .WORD 30

ADR R0 MUTEX		;wait here for mutex (allows the producer to complete initialization of In/Out/Buffer Shm regions)
SWI 12
SWI 13

ADR R2 InAdr		;for each region, get the address for where to store the shm address
ADR R0 InKey		;get the shm key
SWI 21			;attach to the shm region
STR R0 R2		;store the shm region

ADR R2 OutAdr
ADR R0 OutKey
SWI 21
STR R0 R2

ADR R2 BufferAdr
ADR R0 BufferKey
SWI 21
STR R0 R2

MutexLoop
	MVI R1 4	;R1 = size of int in bytes

	InEqualOut
		ADR R2 InAdr	;R2 = In
		LDR R2 R2
		LDR R2 R2

		ADR R3 OutAdr	;R3 = Out
		LDR R3 R3
		LDR R3 R3

				;R4 = Buffersize
		ADR R4 Buffersize
		LDR R4 R4

		ADD R5 R3 R1 	;R5 = Out + 4

	Mod	CMP R5 R4	;mod function is finished if R5 - R4 <= 0 (Out+4 - Buffersize <= 0)
		BLT ModDone
		BEQ ModDone

		SUB R5 R5 R4	;R5 = Out + 4 - Buffersize
		B Mod
	ModDone	
		CMP R3 R2	;while (In != Out), branch
		BEQ InEqualOut
	


	;R2 = in (and later the address to store in + 1)
	;R3 = the produced value
	;R4 = the address of where to store	
	;R5 = out + 4 (really in + 4 because an int is 4 bytes)

	ADR R0 MUTEX
	SWI 12			;lock mutex

	;check

	ADR R4 BufferAdr	;R4 = address for buffer address
	LDR R4 R4		;R4 = buffer base address
	ADD R4 R4 R3		;R4 += Out
	LDR R2 R4		;R2 = value at (Buffer + Out)		

	ADR R3 OutAdr
	LDR R3 R3
	STR R5 R3		;store Out + 4 mod buffersize (R5) at Out address (R3)

	SWI 13			;unlock mutex

	SWI 32			;print out consumed value

	MVI R1 1
	ADR R3 TimesToLoop
	LDR R3 R3
	CMP R3 R1
	SUB R3 R3 R1
	ADR R1 TimesToLoop
	STR R3 R1
	BNE MutexLoop	

	SWI 0

	
