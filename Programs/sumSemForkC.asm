InOutMutex .STRING InOut
ConsumeCountMutex .STRING ConsumeCountMutex

EMPT .STRING Empty	;sephamore/mutex keys
FULL .STRING Full

InKey .STRING In
OutKey .STRING Out
BufferKey .STRING Buffer
ConsumeCountKey .STRING ConsumeCount
NKey .STRING N

InAdr .WORD
OutAdr .WORD
BufferAdr .WORD
ConsumeCountAdr .WORD
NAdr .WORD

Buffersize .WORD 24

;;;;;;CODE SECTION;;;;;;;;

ADR R0 ConsumeCountMutex
SWI 11

MVI R1 4			;size of shm
ADR R2 ConsumeCountAdr		;place to store shm address
ADR R0 ConsumeCountKey		;input for shm key
SWI 20				;returns shm address to R0
STR R0 R2			;store shm address
LDR R2 R2			;dereference shm address
MVI R1 0			;initialization value for shm
STR R1 R2			;store initialization value

ADR R0 InOutMutex		;wait here for mutex (allows the producer to complete initialization of In/Out/Buffer Shm regions)
SWI 12
SWI 13

SWI 1

ADR R2 NAdr		;same as above except for N
ADR R0 NKey		
SWI 21			
STR R0 R2	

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

MVI R1 4			;R1 = size of int in bytes


GetNextConsumed
	ADR R0 FULL	;wait full
	SWI 12
	ADR R0 InOutMutex
	SWI 12			;lock mutex
	
	ADR R2 InAdr		;R2 = In
	LDR R2 R2
	LDR R2 R2
	ADR R3 OutAdr		;R3 = Out
	LDR R3 R3
	LDR R3 R3

	ADR R4 BufferAdr	;R4 = address for buffer address
	LDR R4 R4		;R4 = buffer base address
	ADD R4 R4 R3		;R4 += Out
	LDR R2 R4		;R2 = value at (Buffer + Out)		
	
	ADR R4 Buffersize	;R4 = Buffersize
	LDR R4 R4
	ADD R5 R3 R1 		;R5 = Out + 4

	CMP R5 R4
	BLT NotTooBig
	SUB R5 R5 R4
NotTooBig
	ADR R3 OutAdr
	LDR R3 R3
	STR R5 R3
	ADR R0 InOutMutex
	SWI 13
	ADR R0 EMPT	;signal empty
	SWI 13

Consume
	ADR R0 ConsumeCountMutex
	SWI 12
	
	ADR R3 ConsumeCountAdr		;R3 = Out
	LDR R3 R3	
	LDR R3 R3

	ADR R5 NAdr
	LDR R5 R5
	LDR R5 R5

	MVI R4 1
	ADD R3 R3 R4
	CMP R5 R3

	BEQ Cleanup

	ADR R5 ConsumeCountAdr
	LDR R5 R5
	STR R3 R5

	SWI 32			;print out consumed value

Release
	ADR R0 ConsumeCountMutex
	SWI 13
	B GetNextConsumed

Cleanup
	SWI 13
	SWI 0

