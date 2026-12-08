"""
복셀 모델 생성 도구 (난입 동물용)

사용법:
    pip install numpy matplotlib
    python voxel_model.py            # Tiger.obj, Tiger.mtl, preview.png 생성

새 동물 추가:
    1. PAL에 필요한 색을 추가 (번호: (이름, (r, g, b)))
    2. build_tiger()를 참고해 build_<동물>() 작성. 좌표: x=폭, y=위, z=앞(+z가 머리 방향)
    3. __main__에서 build/preview/export 호출
    4. preview.png로 모양 확인 후 .obj/.mtl 두 파일을 함께 Assets/2.GameResource 모델 폴더에 넣기

규칙:
    - 원점 = 발바닥 중앙(바닥 y=0, x·z 중심). 프리팹에서 자식 모델 Position (0,0,0)으로 두면 바닥 위에 섬
    - 1복셀 = 0.055 유닛 (호랑이 기준 길이 약 1.2칸). 동물마다 크기 비교해서 조정
    - 바깥에 드러난 면만 내보내므로 면 수가 적음
"""
import numpy as np

# 색 팔레트
PAL = {
 1: ("Orange", (0.96, 0.58, 0.22)),
 2: ("Black",  (0.15, 0.12, 0.12)),
 3: ("White",  (0.98, 0.95, 0.88)),
 4: ("Pink",   (0.95, 0.55, 0.60)),
 5: ("Navy",   (0.24, 0.29, 0.42)),
}

def build_penguin():
    # 펭귄 전용 진한 색 (PAL을 덮어씀: 주황, 검정, 흰색, 분홍, 남색)
    PAL.update({1: ("Orange", (1.00, 0.52, 0.08)), 2: ("Black", (0.07, 0.06, 0.10)),
                3: ("White", (1.00, 0.98, 0.94)), 4: ("Pink", (1.00, 0.42, 0.55))})
    PAL[5] = ("Navy", (0.10, 0.16, 0.36))
    W, H, L = 11, 18, 9
    v = np.zeros((W, H, L), dtype=int)
    def box(x0,x1,y0,y1,z0,z1,c): v[x0:x1+1, y0:y1+1, z0:z1+1] = c
    def put(x,y,z,c): v[x,y,z] = c

    box(2,4,0,0,3,7,1); box(6,8,0,0,3,7,1)      # 발
    box(1,9,1,7,1,6,5)                          # 몸통 (짧게)
    for y in (1,7):
        for x in (1,9):
            for z in (1,6): put(x,y,z,0)
    box(2,8,1,6,6,6,3); box(3,7,2,5,7,7,3)      # 배
    box(0,0,3,6,2,4,5); put(0,2,3,5)            # 날개
    box(10,10,3,6,2,4,5); put(10,2,3,5)
    box(4,6,1,1,0,0,5)                          # 꼬리
    box(1,9,8,16,1,7,5)                         # 머리 (크게)
    for y in (8,16):
        for x in (1,9):
            for z in (1,7): put(x,y,z,0)
    box(1,1,16,16,1,7,0); box(9,9,16,16,1,7,0)
    put(5,17,4,5); put(5,17,5,5)                # 머리 위 삐침 털
    box(2,8,9,13,7,7,3)                         # 하트 모양 얼굴
    box(3,4,14,14,7,7,3); box(6,7,14,14,7,7,3)
    box(3,4,11,12,7,7,2); box(6,7,11,12,7,7,2)  # 큰 눈 (2×2)
    put(2,10,7,4); put(8,10,7,4)                # 볼
    box(4,6,10,10,8,8,1)                        # 부리
    return v

def build_tiger():
    # 낮고 긴 몸, 작은 머리, 날카로운 눈 + 화난 눈썹, 송곳니, 볼 갈기, 굵은 줄무늬
    PAL.clear(); PAL.update({1: ("Orange", (0.98, 0.50, 0.10)), 2: ("Black", (0.08, 0.06, 0.07)),
        3: ("White", (1.00, 0.97, 0.90)), 4: ("Eye", (0.80, 0.95, 0.20))})
    v = np.zeros((10, 14, 26), dtype=int)
    def box(x0,x1,y0,y1,z0,z1,c): v[x0:x1+1, y0:y1+1, z0:z1+1] = c
    def put(x,y,z,c): v[x,y,z] = c

    for lx in (1,7):                            # 다리 + 흰 발
        for lz in (5,16):
            box(lx,lx+1,0,3,lz,lz+2,1); box(lx,lx+1,0,0,lz,lz+2,3)
    box(1,8,4,8,4,19,1)                         # 몸통 (낮고 김)
    box(2,7,4,4,6,17,3)                         # 배
    for z in (6,9,12,15):                       # 비스듬한 줄무늬
        box(2,7,8,8,z,z,2)
        for sx in (1,8):
            put(sx,8,z,2); put(sx,7,z,2); put(sx,6,z+1,2); put(sx,5,z+1,2)
    box(2,7,6,12,19,24,1)                       # 머리
    box(1,1,6,8,20,23,3); box(8,8,6,8,20,23,3)  # 볼 갈기
    box(2,2,6,7,24,24,3); box(7,7,6,7,24,24,3)
    box(3,6,6,8,25,25,3)                        # 주둥이
    box(4,5,8,8,25,25,2)                        # 코
    put(4,6,25,2); put(5,6,25,2)                # 입
    put(3,5,25,3); put(6,5,25,3)                # 송곳니
    put(3,10,24,4); put(6,10,24,4)              # 눈
    put(4,10,24,2); put(5,10,24,2)              # 미간
    put(2,11,24,2); put(3,11,24,2); put(6,11,24,2); put(7,11,24,2)   # 화난 눈썹
    put(2,12,24,2); put(7,12,24,2)
    put(4,12,24,2); put(5,12,24,2)              # 이마 줄무늬
    box(3,6,12,12,21,21,2); box(3,6,12,12,23,23,2)   # 머리 위 줄무늬
    box(2,7,9,9,20,20,2)                        # 머리 옆 줄무늬
    box(2,2,13,13,20,21,1); put(2,13,21,2)      # 귀
    box(7,7,13,13,20,21,1); put(7,13,21,2)
    box(4,5,7,7,1,3,1); box(4,5,8,11,0,0,1)     # 꼬리
    box(4,5,9,9,0,0,2); box(4,5,7,7,2,2,2)
    box(4,5,12,12,0,1,2)                        # 꼬리 끝
    return v

def build_chicken():
    PAL.clear(); PAL.update({1: ("White", (1.00, 0.98, 0.94)), 2: ("Red", (0.95, 0.18, 0.18)),
        3: ("Yellow", (1.00, 0.74, 0.08)), 4: ("Black", (0.07, 0.06, 0.08)), 5: ("Pink", (1.00, 0.50, 0.60))})
    v = np.zeros((9, 15, 10), dtype=int)
    def box(x0,x1,y0,y1,z0,z1,c): v[x0:x1+1, y0:y1+1, z0:z1+1] = c
    def put(x,y,z,c): v[x,y,z] = c

    box(2,3,0,0,4,6,3); box(5,6,0,0,4,6,3)      # 발
    box(2,3,1,1,4,4,3); box(5,6,1,1,4,4,3)      # 다리
    box(1,7,2,7,1,7,1)                          # 몸통
    for y in (2,7):
        for x in (1,7):
            for z in (1,7): put(x,y,z,0)
    box(3,5,6,9,0,0,1); put(4,10,0,1)           # 꼬리 깃
    box(0,0,3,6,2,5,1); box(8,8,3,6,2,5,1)      # 날개
    box(2,6,8,12,4,8,1)                         # 머리
    for x in (2,6):
        for z in (4,8): put(x,12,z,0)
    box(4,4,13,13,5,7,2); put(4,14,5,2); put(4,14,7,2)   # 볏
    box(3,5,10,10,9,9,3); put(4,9,9,3)          # 부리
    put(4,8,9,2)                                # 턱밑 볏
    put(3,11,8,4); put(5,11,8,4)                # 눈
    put(2,10,8,5); put(6,10,8,5)                # 볼
    return v

def build_bull():
    # 솟은 어깨 혹, 숙인 머리, 바깥으로 휘었다 앞으로 꺾이는 큰 뿔, 빨간 눈, 짙은 적갈색
    PAL.clear(); PAL.update({1: ("Body", (0.36, 0.17, 0.11)), 2: ("Dark", (0.12, 0.08, 0.07)),
        3: ("Horn", (0.98, 0.94, 0.82)), 4: ("Muzzle", (0.62, 0.40, 0.32)), 5: ("RedEye", (1.00, 0.18, 0.10)),
        6: ("Gold", (1.00, 0.80, 0.15)), 7: ("HornTip", (0.30, 0.25, 0.22))})
    v = np.zeros((14, 17, 24), dtype=int)
    def box(x0,x1,y0,y1,z0,z1,c): v[x0:x1+1, y0:y1+1, z0:z1+1] = c
    def put(x,y,z,c): v[x,y,z] = c

    for lx in (3,9):                            # 다리 + 발굽
        for lz in (3,14):
            box(lx,lx+1,0,4,lz,lz+2,1); box(lx,lx+1,0,0,lz,lz+2,2)
    box(3,10,5,10,1,9,1)                        # 엉덩이
    box(2,11,5,13,9,17,1)                       # 어깨·가슴
    for x in (2,11):
        for z in (9,17): put(x,13,z,0)
    box(4,9,14,14,10,15,1); box(4,9,15,15,11,13,1)   # 어깨 혹
    box(6,7,8,10,0,0,1); box(6,7,5,7,0,0,2)     # 꼬리 + 술
    box(4,9,5,11,17,21,1)                       # 머리 (숙임)
    box(4,9,5,7,22,22,4)                        # 주둥이
    put(5,7,22,2); put(8,7,22,2)                # 콧구멍
    box(6,7,4,4,22,22,6); put(5,5,23,6); put(8,5,23,6); box(6,7,4,4,23,23,6)   # 코뚜레
    put(5,9,21,5); put(8,9,21,5)                # 빨간 눈
    put(4,10,21,2); put(5,10,21,2); put(8,10,21,2); put(9,10,21,2)   # 눈썹
    box(6,7,11,11,18,21,2)                      # 앞머리
    box(1,3,10,11,19,20,3); box(10,12,10,11,19,20,3)   # 뿔: 옆으로
    box(0,1,12,14,19,20,3); box(12,13,12,14,19,20,3)   # 위로
    box(0,1,15,15,20,21,3); box(12,13,15,15,20,21,3)   # 앞으로 꺾임
    box(0,0,16,16,21,22,7); box(13,13,16,16,21,22,7)   # 끝
    put(3,9,18,1); put(10,9,18,1)               # 귀
    return v

def build_owl():
    # 큰 동그란 몸, 바깥으로 뻗은 귀깃, 하트 모양 크림색 얼굴판, 4×4 큰 노란 눈, 작은 부리, 배 V무늬, 나뭇가지
    PAL.clear(); PAL.update({1: ("Brown", (0.60, 0.40, 0.24)), 2: ("DarkBrown", (0.36, 0.23, 0.14)),
        3: ("Cream", (1.00, 0.94, 0.80)), 4: ("Belly", (0.93, 0.82, 0.62)), 5: ("Yellow", (1.00, 0.78, 0.10)),
        6: ("Black", (0.07, 0.05, 0.06)), 7: ("White", (1.00, 1.00, 1.00)), 8: ("Orange", (1.00, 0.55, 0.12)),
        9: ("Pink", (1.00, 0.55, 0.62)), 10: ("Branch", (0.45, 0.29, 0.16)), 11: ("Leaf", (0.45, 0.80, 0.30))})
    v = np.zeros((13, 18, 10), dtype=int)
    def box(x0,x1,y0,y1,z0,z1,c): v[x0:x1+1, y0:y1+1, z0:z1+1] = c
    def put(x,y,z,c): v[x,y,z] = c

    box(0,12,0,1,5,8,10)                        # 나뭇가지
    put(12,2,6,11); put(12,2,7,11); put(11,2,7,11)   # 잎
    box(2,10,2,8,2,7,1)                         # 몸통
    for x in (2,10):
        for z in (2,7): box(x,x,2,8,z,z,0)
    box(4,8,3,7,7,7,4); box(4,8,3,6,8,8,4)      # 배
    put(5,5,8,2); put(6,4,8,2); put(7,5,8,2)    # 배 V무늬
    box(4,5,2,2,7,8,8); box(7,8,2,2,7,8,8)      # 발
    box(1,1,3,8,3,6,2); box(11,11,3,8,3,6,2)    # 날개
    put(1,2,4,2); put(1,2,5,2); put(11,2,4,2); put(11,2,5,2)
    box(5,7,2,4,1,1,2)                          # 꼬리
    box(1,11,9,15,2,8,1)                        # 머리
    box(1,1,15,15,2,8,0); box(11,11,15,15,2,8,0); box(2,10,15,15,2,2,0)
    put(4,15,4,3); put(8,15,6,3); put(6,15,3,3) # 머리 위 점무늬
    box(1,3,16,16,4,6,1); box(1,2,17,17,4,6,1); box(1,1,17,17,4,6,2)     # 귀깃
    box(9,11,16,16,4,6,1); box(10,11,17,17,4,6,1); box(11,11,17,17,4,6,2)
    box(1,11,9,14,8,8,3)                        # 하트 얼굴판
    for (x,y) in ((1,9),(1,14),(11,9),(11,14),(6,14)): put(x,y,8,1)
    for ex in (2,7):                            # 큰 눈
        box(ex,ex+3,10,13,9,9,5)
        for (x,y) in ((ex,10),(ex,13),(ex+3,10),(ex+3,13)): put(x,y,9,0)
        box(ex+1,ex+2,11,12,9,9,6); put(ex+1,12,9,7)
    box(6,6,10,11,9,9,8)                        # 부리
    put(3,9,9,9); put(9,9,9,9)                  # 볼
    return v

def build_mole():
    # 안전모 두더지: 흙더미에서 상반신, 둥글게 다듬은 노란 안전모(차양·능선·테 두른 랜턴), 반짝이 2×2 눈,
    # 큰 분홍 코, 앞니, 분홍 볼, 분홍 삽 앞발
    PAL.clear(); PAL.update({1: ("Fur", (0.40, 0.33, 0.36)), 2: ("FurDark", (0.27, 0.22, 0.25)),
        3: ("Nose", (1.00, 0.45, 0.58)), 4: ("Paw", (1.00, 0.68, 0.72)), 5: ("Black", (0.07, 0.05, 0.06)),
        6: ("Helmet", (1.00, 0.80, 0.12)), 7: ("Lamp", (1.00, 1.00, 0.70)), 8: ("Dirt", (0.50, 0.33, 0.19)),
        9: ("DirtDark", (0.36, 0.23, 0.13)), 10: ("Belly", (0.62, 0.54, 0.55)), 11: ("Blush", (1.00, 0.58, 0.66)),
        12: ("White", (1.00, 1.00, 1.00)), 13: ("Claw", (1.00, 0.90, 0.88)), 14: ("HelmetDark", (0.93, 0.64, 0.06)),
        15: ("LampFrame", (0.36, 0.35, 0.38))})
    v = np.zeros((12, 17, 10), dtype=int)
    def box(x0,x1,y0,y1,z0,z1,c): v[x0:x1+1, y0:y1+1, z0:z1+1] = c
    def put(x,y,z,c): v[x,y,z] = c

    box(1,10,0,0,0,9,8); box(0,11,0,0,1,8,8)    # 흙더미 바닥
    box(1,10,1,1,1,8,8)                         # 흙더미 둘레
    for (x,y,z) in ((0,1,4),(11,1,5),(3,1,0),(8,1,9),(10,1,1)): put(x,y,z,9)
    put(1,2,2,8); put(10,2,6,8); put(2,2,8,8)
    box(2,9,1,8,2,7,1)                          # 몸통
    for x in (2,9):
        for z in (2,7): box(x,x,2,12,z,z,0)
    box(4,7,2,6,8,8,10)                         # 배
    box(2,9,9,12,2,7,1)                         # 머리
    for x in (2,9):
        for z in (2,7): put(x,12,z,0)
    box(2,9,9,9,2,2,2)                          # 뒷머리 그늘
    box(4,7,8,9,8,8,1)                          # 주둥이
    box(5,6,9,10,9,9,3); put(4,9,9,3); put(7,9,9,3)   # 큰 분홍 코
    put(5,8,9,12); put(6,8,9,12)                # 앞니
    for ex in (3,7):                            # 반짝이 2×2 눈
        box(ex,ex+1,10,11,7,7,5); put(ex,11,7,12)
    put(3,9,7,11); put(8,9,7,11)                # 볼
    box(1,3,3,4,7,9,4); box(8,10,3,4,7,9,4)     # 앞발
    box(1,3,2,2,8,9,13); box(8,10,2,2,8,9,13)   # 발톱
    box(2,9,13,13,2,7,6); box(1,1,13,13,3,6,6); box(10,10,13,13,3,6,6)   # 안전모 챙
    box(3,8,13,13,8,8,6)                        # 앞 차양
    box(3,8,14,14,2,7,6); box(2,9,14,14,3,6,6)  # 지붕 아랫단
    box(4,7,15,15,3,6,6); box(3,8,15,15,4,5,6)  # 지붕 윗단
    box(5,6,16,16,3,6,14); box(5,6,15,15,2,2,14); box(5,6,15,15,7,7,14)   # 가운데 능선
    box(4,7,14,14,8,8,15); box(5,6,14,14,8,8,7) # 랜턴 테 + 불빛
    return v

GIRAFFE_PAL = {1: ("Yellow", (0.98, 0.76, 0.32)), 2: ("Patch", (0.58, 0.32, 0.13)), 3: ("Cream", (1.00, 0.93, 0.74)),
    4: ("Black", (0.07, 0.05, 0.05)), 5: ("White", (1.00, 1.00, 1.00)), 6: ("Horn", (0.55, 0.36, 0.18)),
    7: ("Lid", (0.86, 0.60, 0.22)), 8: ("Hoof", (0.30, 0.20, 0.12)), 9: ("Tongue", (0.55, 0.38, 0.80)),
    10: ("HornTip", (0.30, 0.18, 0.09))}

def _smug_eye(v, x0, x1, y, z, glint_x):
    # 반쯤 감긴 눈: 윗줄 눈꺼풀, 아랫줄 까만 눈 + 반짝이
    v[x0:x1+1, y+1, z] = 7; v[x0:x1+1, y, z] = 4; v[glint_x, y, z] = 5

def build_giraffe():
    # 맵 위 기린 (진한 황금색, 짙은 무늬, 굵은 목·다리·뿔, 동그란 큰 눈 + 씩 웃는 입)
    # 높이 36칸 → 프리팹 Scale 1.8에서 약 3.6 (카메라 높이 약 4.5보다 낮아야 얼굴이 보임)
    PAL.clear(); PAL.update(GIRAFFE_PAL)
    v = np.zeros((13, 36, 17), dtype=int)
    def box(x0,x1,y0,y1,z0,z1,c): v[x0:x1+1, y0:y1+1, z0:z1+1] = c
    def put(x,y,z,c): v[x,y,z] = c
    for lx in (3, 8):                           # 굵은 다리 + 발굽
        for lz in (2, 11):
            box(lx,lx+1,0,9,lz,lz+1,1); box(lx,lx+1,0,1,lz,lz+1,8); put(lx,6,lz+1,2)
    box(2,10,10,15,1,13,1)                      # 몸통
    for (px,py,pz) in ((2,13,3),(2,11,7),(2,13,10),(10,12,2),(10,14,6),(10,11,10),(4,15,3),(7,15,6),(4,15,10),(8,15,11)):
        for dx in range(2):
            for dz in range(2):
                x = px if px in (2, 10) else px + dx
                y = 15 if py == 15 else py - dx
                if v[x, y, pz+dz] != 0: v[x, y, pz+dz] = 2
    box(6,6,11,14,0,0,1); box(6,6,9,10,0,0,8)   # 꼬리 + 술
    box(5,8,16,27,9,12,1)                       # 굵은 목
    for y in (17, 21, 25):
        box(5,6,y,y+1,12,12,2); box(7,8,y+2,y+3,12,12,2); put(5,y+2,10,2); put(8,y,10,2)
    box(6,7,16,28,8,8,2)                        # 갈기
    box(3,10,27,32,9,15,1)                      # 큰 머리
    for x in (3, 10):
        for z in (9, 15): put(x,32,z,0)
    box(4,9,27,28,16,16,3); box(5,8,29,29,16,16,3)   # 둥근 주둥이
    put(5,29,16,2); put(8,29,16,2)              # 콧구멍
    put(6,27,16,4); put(7,27,16,4)              # 씩 웃는 입
    box(4,5,30,31,15,15,4); box(8,9,30,31,15,15,4); put(4,31,15,5); put(8,31,15,5)   # 동그란 큰 눈 + 반짝이
    box(1,2,31,31,11,12,1); box(11,12,31,31,11,12,1); put(1,31,13,2); put(12,31,13,2)   # 귀
    box(4,5,33,34,11,12,6); box(8,9,33,34,11,12,6); box(4,5,35,35,11,12,10); box(8,9,35,35,11,12,10)   # 굵은 뿔
    put(6,32,11,2); put(7,32,13,2)              # 머리 무늬
    return v

def build_giraffe_neck():
    # 화면 앞에 띄울 굵은 목 8×8 + 큰 머리 14칸 (원점 = 목 아래 끝, 얼굴 +z)
    PAL.clear(); PAL.update(GIRAFFE_PAL)
    v = np.zeros((16, 52, 12), dtype=int)
    def box(x0,x1,y0,y1,z0,z1,c): v[x0:x1+1, y0:y1+1, z0:z1+1] = c
    def put(x,y,z,c): v[x,y,z] = c
    box(4,11,0,40,2,9,1)                        # 굵은 목
    for i, y in enumerate((1, 8, 15, 22, 29, 35)):   # 큰 무늬
        fx = 5 if i % 2 == 0 else 8; box(fx,fx+2,y,y+3,9,9,2)
        fx2 = 9 if i % 2 == 0 else 4; box(fx2,fx2+1,y+4,y+5,9,9,2)
        sx = 11 if i % 2 == 0 else 4; box(sx,sx,y+2,y+4,4,7,2)
    box(1,14,41,48,1,10,1)                      # 큰 머리
    for x in (1, 14):
        for y in (41, 48):
            for z in (1, 10): put(x,y,z,0)
    box(4,11,41,43,11,11,3); box(5,10,44,44,11,11,3)   # 둥근 주둥이
    put(6,43,11,2); put(9,43,11,2)              # 콧구멍
    put(5,42,11,4); put(10,42,11,4); box(6,9,41,41,11,11,4)   # 씩 웃는 입 (U자)
    for ex in (3, 10): box(ex,ex+2,45,47,10,10,4); put(ex,47,10,5)   # 큰 3×3 눈 + 반짝이
    box(3,5,48,48,10,10,1); box(10,12,48,48,10,10,1)
    box(0,0,46,46,4,6,1); box(15,15,46,46,4,6,1); put(0,46,7,2); put(15,46,7,2)          # 귀
    box(4,5,49,50,4,5,6); box(10,11,49,50,4,5,6); box(4,5,51,51,4,5,10); box(10,11,51,51,4,5,10)   # 굵은 뿔
    box(7,8,48,48,3,5,2); put(3,48,6,2); put(12,48,3,2)      # 머리 무늬
    return v

def build_whale():
    # 고래 v2: 옆모습이 보이게 세울 길쭉한 고래 (머리 +z, 꼬리 -z). 게임에서는 카메라와 직각으로 세워서
    # 옆구리(눈·입선)가 화면을 봄. 큰 머리 → 꼬리로 가늘어지는 몸, 긴 입선, 하얀 배 주름, 몸 옆 작은 눈,
    # 옆지느러미, 위로 휘어 올라간 꼬리 + 가로로 넓은 꼬리지느러미, 머리 위 숨구멍
    PAL.clear(); PAL.update({1: ("Blue", (0.38, 0.62, 0.96)), 2: ("BlueDark", (0.22, 0.42, 0.80)),
        3: ("Belly", (0.95, 0.97, 1.00)), 4: ("Pleat", (0.70, 0.80, 0.95)), 5: ("Black", (0.05, 0.06, 0.10)),
        6: ("White", (1.00, 1.00, 1.00)), 7: ("Blush", (1.00, 0.62, 0.72)), 8: ("Blowhole", (0.16, 0.30, 0.60)),
        9: ("Mouth", (0.12, 0.20, 0.42))})
    W, H, L = 14, 15, 36
    v = np.zeros((W, H, L), dtype=int)
    def box(x0,x1,y0,y1,z0,z1,c): v[x0:x1+1, y0:y1+1, z0:z1+1] = c
    def put(x,y,z,c): v[x,y,z] = c
    for z in range(4, L):                       # 몸통 (머리 크고 뭉툭, 뒤로 가늘어짐)
        zc = z + 0.5
        k = 1.0 if zc >= 22 else max(0.0, (zc - 4) / 18.0)
        rx = 2.2 + 4.3 * k ** 0.5; ry = 2.0 + 4.0 * k ** 0.5
        cy = 1.2 + ry
        if zc > 31:
            f = (zc - 31) / 5.0
            rx *= max(0, 1 - f*f) ** 0.5; ry *= max(0, 1 - f*f*0.8) ** 0.5
        for x in range(W):
            for y in range(H):
                if rx > 0 and ry > 0 and ((x+0.5-7)/rx)**2 + ((y+0.5-cy)/ry)**2 <= 1:
                    v[x,y,z] = 2 if y + 0.5 > cy + ry * 0.45 else 1
    box(6,7,3,5,3,5,1); box(6,7,5,7,1,3,1); box(6,7,7,9,0,1,2)   # 위로 휘는 꼬리자루
    box(1,12,10,10,0,2,2); box(0,2,11,11,0,1,2); box(11,13,11,11,0,1,2); put(6,10,2,0); put(7,10,2,0)   # 꼬리지느러미
    for x in range(W):                          # 하얀 배 + 주름
        for y in range(4):
            for z in range(16, L):
                if v[x,y,z] == 0: continue
                surf = y == 0 or v[x,y-1,z] == 0 or x == 0 or x == W-1 or v[x-1,y,z] == 0 or v[x+1,y,z] == 0
                if surf and abs(x+0.5-7) < 4.5: v[x,y,z] = 4 if z % 2 == 0 else 3
    for side in (0, 1):                         # 양옆: 입선, 입꼬리, 눈, 반짝이, 볼
        def outer(y, z):
            xs = range(W) if side == 0 else range(W-1, -1, -1)
            for x in xs:
                if v[x,y,z] != 0: return x
            return -1
        def paint(y, z, c):
            x = outer(y, z)
            if x >= 0: v[x,y,z] = c
        for z in range(21, 35): paint(4, z, 9)
        paint(5,21,9); paint(5,20,9)
        for (y,z) in ((6,23),(7,23),(6,24),(7,24)): paint(y, z, 5)
        paint(7,23,6); paint(5,24,7); paint(5,25,7)
    box(0,1,1,2,17,20,2); box(12,13,1,2,17,20,2); put(0,1,16,2); put(13,1,16,2)   # 옆지느러미
    for y in range(H-1, -1, -1):                # 숨구멍 (머리 위)
        if v[6,y,27] != 0:
            v[6,y,27] = v[7,y,27] = v[6,y,26] = v[7,y,26] = 8; break
    return v

def build_cat():
    # 고양이 v2: 네 발로 걷는 주황 줄무늬 고양이 (머리 +z, 꼬리 -z). 수평 몸통 + 다리 4개(흰 발), 흰 배,
    # 등·옆 줄무늬, 위로 솟아 끝이 말린 꼬리, 큰 머리, 크고 뾰족한 귀, 흰 주둥이, 분홍 코, 반짝이 큰 눈, 볼, 이마 M 줄무늬
    PAL.clear(); PAL.update({1: ("Orange", (1.00, 0.66, 0.30)), 2: ("Stripe", (0.86, 0.44, 0.14)),
        3: ("White", (1.00, 0.97, 0.92)), 4: ("Black", (0.08, 0.05, 0.05)), 5: ("Glint", (1.00, 1.00, 1.00)),
        6: ("Pink", (1.00, 0.58, 0.66))})
    v = np.zeros((10, 17, 21), dtype=int)
    def box(x0,x1,y0,y1,z0,z1,c): v[x0:x1+1, y0:y1+1, z0:z1+1] = c
    def put(x,y,z,c): v[x,y,z] = c
    for lx in (2, 6):                           # 다리 4개 + 흰 발
        for lz in (3, 12):
            box(lx,lx+1,0,3,lz,lz+1,1); box(lx,lx+1,0,0,lz,lz+1,3)
    box(2,7,4,8,2,14,1)                         # 몸통
    for x in (2, 7):
        for z in (2, 14): put(x,8,z,0)
    box(3,6,4,4,5,12,3)                         # 흰 배
    for z in (4, 7, 10): box(3,6,8,8,z,z,2); box(2,2,6,8,z,z,2); box(7,7,6,8,z,z,2)   # 줄무늬
    box(4,5,7,8,0,1,1); box(4,5,9,12,0,0,1); box(4,5,13,13,1,2,1)                      # 꼬리
    box(4,5,10,10,0,0,2); box(4,5,12,12,0,0,2); put(4,13,2,2); put(5,13,2,2)
    box(1,8,7,13,13,19,1)                       # 큰 머리
    for x in (1, 8):
        for y in (7, 13):
            for z in (13, 19): put(x,y,z,0)
    box(1,3,14,14,15,17,1); box(1,2,15,15,16,17,1); put(1,16,16,1)   # 왼쪽 귀
    box(6,8,14,14,15,17,1); box(7,8,15,15,16,17,1); put(8,16,16,1)   # 오른쪽 귀
    for (x,y) in ((2,14),(2,15),(7,14),(7,15)): put(x,y,17,6)          # 귀 안쪽 분홍
    put(3,13,19,2); put(4,12,19,2); put(5,12,19,2); put(6,13,19,2)   # 이마 M 줄무늬
    box(3,6,13,13,15,15,2); box(3,6,13,13,17,17,2)
    box(3,6,7,9,20,20,3); box(2,7,7,8,19,19,3)  # 흰 주둥이
    put(4,9,20,6); put(5,9,20,6); put(4,7,20,4); put(5,7,20,4)       # 코, 입
    box(2,3,10,11,19,19,4); box(6,7,10,11,19,19,4); put(2,11,19,5); put(6,11,19,5)   # 반짝이 큰 눈
    put(1,9,18,6); put(8,9,18,6)                # 볼
    return v

def build_elephant():
    # 코끼리 v4 (사용자 참고 이미지 그대로): 회색 각진 코끼리 (머리 +z, 꼬리 -z), 좌우 대칭 (x <-> W-1-x)
    # 굵은 기둥 다리 + 진한 발 + 흰 발톱, 계단식으로 둥글린 큰 몸통, 각진 머리 + 이마 계단 주름,
    # 머리 뒤쪽 옆에 앞을 보고 선 큰 귀(머리보다 위로 솟고 아래로 좁아짐, 진한 테 + 안쪽 밝은 회색),
    # 계단식으로 앞·아래로 길게 내려와 끝이 위로 선 코 + 네모 콧구멍, ㄴ자 흰 상아, 흰 반짝이 검은 눈, 끝이 진한 꼬리
    PAL.clear(); PAL.update({1: ("Gray", (0.67, 0.67, 0.68)), 2: ("Dark", (0.40, 0.40, 0.41)),
        3: ("EarIn", (0.56, 0.56, 0.57)), 4: ("White", (0.97, 0.97, 0.95)), 5: ("Black", (0.03, 0.03, 0.04)),
        6: ("Mid", (0.58, 0.58, 0.59))})
    W, H, L = 22, 23, 38
    v = np.zeros((W, H, L), dtype=int)
    def m(x, y, z, c):
        if 0 <= x < W and 0 <= y < H and 0 <= z < L: v[x,y,z] = c; v[W-1-x,y,z] = c
    def mbox(x0,x1,y0,y1,z0,z1,c):
        for x in range(x0, x1+1):
            for y in range(y0, y1+1):
                for z in range(z0, z1+1): m(x,y,z,c)
    zo = 3
    for lz in (zo+1, zo+13):                    # 다리 + 진한 발 + 흰 발톱
        mbox(5,8,2,8,lz,lz+3,1); mbox(5,8,0,1,lz,lz+3,2)
        m(5,0,lz+3,4); m(8,0,lz+3,4); m(6,1,lz+3,6); m(7,1,lz+3,6)
    for y in range(8, 19):                      # 계단식으로 둥글린 몸통
        inset = 2 if y == 18 else 1 if y in (17, 8) else 0
        for x in range(4+inset, 11):
            for z in range(zo+inset, zo+19-inset):
                if x == 4+inset and z in (zo+inset, zo+18-inset): continue
                m(x,y,z,1)
    hz0, hz1 = zo+17, zo+24                     # 머리
    for y in range(9, 19):
        front = hz1 - (y-16 if y >= 17 else 0) - (11-y if y <= 10 else 0)
        side = 1 if y == 18 else 0
        for x in range(6+side, 11):
            for z in range(hz0, front+1):
                if x == 6+side and z == front: continue
                m(x,y,z,1)
    mbox(8,10,12,16,hz1+1,hz1+1,1); mbox(9,10,11,15,hz1+2,hz1+2,1)   # 이마 계단 주름
    for y in (13, 15): mbox(8,8,y,y,hz1+1,hz1+1,6)
    for y in (12, 14): mbox(9,9,y,y,hz1+2,hz1+2,6)
    ez = hz0 + 1                                # 귀
    for x in range(0, 9):
        for y in range(6, 22):
            cxe, cye = 3.2, 15.0
            rx, ry = 4.6, (5.8 if y >= cye else 8.6)
            if y < cye: rx *= 1.0 - 0.35 * (cye - y) / 8.6
            d = ((x+0.5-cxe)/rx)**2 + ((y+0.5-cye)/ry)**2
            if d > 1: continue
            m(x,y,ez,2); m(x,y,ez+1,3 if d < 0.5 else 2)
    tz = hz1 + 1                                # 코
    for k, (y0, y1) in enumerate(((7,12),(6,11),(5,10),(4,9),(3,8),(3,7),(3,6))): mbox(9,10,y0,y1,tz+k,tz+k,1)
    mbox(9,10,3,9,tz+7,tz+8,1)                  # 위로 선 코끝
    mbox(10,10,9,9,tz+7,tz+8,0); mbox(10,10,8,8,tz+7,tz+8,2)   # 네모 콧구멍
    for k in (1, 3, 5): mbox(9,9,9-k,9-k,tz+k,tz+k,6)          # 코 주름
    mbox(7,8,8,8,tz,tz+2,4); mbox(7,8,9,10,tz+2,tz+2,4)        # ㄴ자 상아
    mbox(6,7,13,14,hz1,hz1,5); m(7,14,hz1,4); mbox(6,6,13,14,hz1-1,hz1-1,5)   # 눈
    mbox(10,10,15,16,zo-1,zo-1,1); mbox(10,10,13,15,zo-2,zo-2,1)              # 꼬리
    mbox(10,10,10,12,zo-3,zo-3,1); mbox(10,10,8,9,zo-3,zo-3,2)
    return v

def _sweep(v, pts, color, ring_color=0, ring_step=1.0, mirror=False):
    # pts: (x, y, z, r)를 이은 관(튜브). 표면에 ring_step마다 주름 고리
    W, H, L = v.shape
    samples = []; s = 0.0
    for a, b in zip(pts, pts[1:]):
        a, b = np.array(a, float), np.array(b, float)
        ln = np.linalg.norm(b[:3] - a[:3]); n = max(1, int(ln / 0.2))
        for k in range(n):
            u = k / n; samples.append(list(a + (b - a) * u) + [s + ln * u])
        s += ln
    samples.append(list(pts[-1]) + [s]); S = np.array(samples)
    for x in range(W):
        for y in range(H):
            for z in range(L):
                d = np.linalg.norm(S[:, :3] - (x+0.5, y+0.5, z+0.5), axis=1) - S[:, 3]
                i = int(np.argmin(d))
                if d[i] > 0: continue
                c = ring_color if ring_color and d[i] > -1.2 and (S[i, 4] % ring_step) < 0.9 else color
                v[x, y, z] = c
                if mirror: v[W-1-x, y, z] = c


def build_elephant_hd():
    # 코끼리 v5 (게임에 쓰는 버전): build_elephant()를 2배 해상도로 키우고 코·상아·꼬리를 둥근 단면으로 새로 깎음.
    # 코 = 굵게 내려와 둥글게 꺾여 위로 서고 주름 고리 + 평평한 끝 + 둥근 콧구멍, 상아 = 끝이 위로 휨,
    # 꼬리 = 등 뒤에서 뒤로 뻗었다가 아래로 휘고 주름 + 진한 털 술(갈래 3개). export_obj 배율 0.0275 (원래 크기 유지)
    old = build_elephant(); ow, oh, ol = old.shape; sz = 8
    v = np.zeros((ow*2, oh*2, ol*2 + sz), dtype=int)
    for x, y, z in zip(*np.nonzero(old)):
        if (z >= 28 and y <= 10) or z >= 30 or z < 3: continue      # 옛 코·상아·꼬리
        v[x*2:x*2+2, y*2:y*2+2, z*2+sz:z*2+sz+2] = old[x, y, z]
    W, H, L = v.shape; cx = W / 2
    _sweep(v, [(cx,23,54+sz,5.6),(cx,19,59+sz,5.2),(cx,14,64+sz,4.7),(cx,10.5,68.5+sz,4.3),
               (cx,9.5,72.5+sz,4.0),(cx,12,76+sz,3.8),(cx,17,77.5+sz,3.6),(cx,21.5,77.5+sz,3.5)], 1, 6, 2.6)
    for x in range(W):                          # 코끝: 평평하게 + 둥근 콧구멍
        for y in range(H):
            for z in range(66+sz, L):
                if v[x,y,z] == 0: continue
                r = ((x+0.5-cx)**2 + (z+0.5-77.5-sz)**2) ** 0.5
                if y >= 23 and r < 5: v[x,y,z] = 0
                elif y >= 21 and r < 1.9: v[x,y,z] = 0
                elif y == 20 and r < 1.9: v[x,y,z] = 2
                elif y == 22 and r < 3.6: v[x,y,z] = 6
    _sweep(v, [(15,17,53+sz,1.6),(14.6,15.5,58+sz,1.5),(14.4,16.5,62+sz,1.3),(14.4,19.5,64+sz,1.0),(14.6,21.5,64.2+sz,0.7)], 4, mirror=True)
    _sweep(v, [(cx,33,2+sz,1.9),(cx,32,-2+sz,1.7),(cx,29,-5+sz,1.5),(cx,25,-6.5+sz,1.4),(cx,21,-6.8+sz,1.3)], 1, 6, 2.2)
    _sweep(v, [(cx,21,-6.8+sz,2.0),(cx,17.5,-6.8+sz,2.2)], 2)
    for end in ((cx-2,13.5,-7.2+sz,0.8),(cx+2,13.5,-7.2+sz,0.8),(cx,13,-5.4+sz,0.8)):
        _sweep(v, [(cx,17.5,-6.8+sz,1.1), end], 2)
    return v

def build_elephant_round():
    # 코끼리 v6 (지금 게임에 쓰는 것): build_elephant() 해상도 그대로 두고 코·상아·꼬리만 둥근 튜브로 다시 깎음.
    # (2배 해상도 build_elephant_hd는 "너무 잘게 쪼개져 보인다"는 피드백으로 안 씀) export_obj 배율 0.055
    old = build_elephant(); ow, oh, ol = old.shape; sz = 3
    v = np.zeros((ow, oh, ol + sz), dtype=int)
    for x, y, z in zip(*np.nonzero(old)):
        if (z >= 28 and y <= 10) or z >= 30 or z < 3: continue      # 옛 코·상아·꼬리
        v[x, y, z+sz] = old[x, y, z]
    W, H, L = v.shape; cx = W / 2
    _sweep(v, [(cx,11.5,27+sz,2.9),(cx,9.5,29.5+sz,2.7),(cx,7,32+sz,2.4),(cx,5.2,34.2+sz,2.2),
               (cx,4.8,36.2+sz,2.1),(cx,6,38+sz,2.0),(cx,8.5,38.8+sz,1.9),(cx,10.5,38.8+sz,1.9)], 1, 6, 2.0)
    for x in range(W):                          # 코끝: 평평하게 + 콧구멍
        for y in range(H):
            for z in range(33+sz, L):
                if v[x,y,z] == 0: continue
                r = ((x+0.5-cx)**2 + (z+0.5-38.8-sz)**2) ** 0.5
                if y >= 11 and r < 3: v[x,y,z] = 0
                elif y == 10 and r < 1.1: v[x,y,z] = 2
    _sweep(v, [(7.6,8.6,26.5+sz,0.9),(7.4,7.9,29+sz,0.85),(7.3,8.4,31+sz,0.75),(7.3,10,32+sz,0.6)], 4, mirror=True)
    _sweep(v, [(cx,16.5,1+sz,0.9),(cx,16,-1+sz,0.8),(cx,14.5,-2.5+sz,0.75),(cx,12,-3+sz,0.7)], 1)
    _sweep(v, [(cx,11.5,-3+sz,1.0),(cx,9.5,-3+sz,1.1)], 2)
    return v

def build_elephant_step():
    # 코끼리 v7 (지금 게임에 쓰는 것): 참고 이미지처럼 네모 단면 계단식 코 — 얼굴에서 한 칸 앞으로 갈 때마다 한 칸씩
    # 내려가다가 앞으로 꺾여 네모 기둥으로 서고 꼭대기에 네모 콧구멍. ㄴ자 상아, 꼬리는 build_elephant_round와 같음
    old = build_elephant(); ow, oh, ol = old.shape; sz = 3
    v = np.zeros((ow, oh, ol + sz), dtype=int)
    for x, y, z in zip(*np.nonzero(old)):
        if z >= 28 or z < 3: continue      # 옛 코·상아·꼬리 + 이마 계단 주름(앞에서 줄이 많아 보여서 뺌)
        v[x, y, z+sz] = old[x, y, z]
    W, H, L = v.shape
    def mbox(x0,x1,y0,y1,z0,z1,c):
        for x in range(x0, x1+1): v[x, y0:y1+1, z0:z1+1] = c; v[W-1-x, y0:y1+1, z0:z1+1] = c
    tz = 28 + sz
    mbox(8,10,9,14,tz,tz,1); mbox(8,10,7,12,tz+1,tz+1,1)          # 코 (2칸 짧게)
    for k, (y0, y1) in enumerate(((6,11),(5,10),(4,9),(3,8),(3,6)), start=2): mbox(9,10,y0,y1,tz+k,tz+k,1)
    mbox(9,10,3,10,tz+7,tz+9,1)                 # 위로 선 네모 기둥
    mbox(10,10,10,10,tz+8,tz+8,0); mbox(10,10,9,9,tz+8,tz+8,2)     # 네모 콧구멍
    mbox(9,10,3,3,tz+5,tz+5,0); mbox(9,10,3,3,tz+9,tz+9,0)         # 코 아래 다듬기
    mbox(9,9,3,3,tz+6,tz+8,0); mbox(9,9,4,4,tz+5,tz+5,0); mbox(9,9,4,4,tz+9,tz+9,0)
    mbox(7,7,8,9,tz,tz+3,4); mbox(7,7,10,11,tz+3,tz+3,4)             # ㄴ자 상아
    cx = W / 2
    _sweep(v, [(cx,16.5,1+sz,0.9),(cx,16,-1+sz,0.8),(cx,14.5,-2.5+sz,0.75),(cx,12,-3+sz,0.7)], 1)
    _sweep(v, [(cx,11.5,-3+sz,1.0),(cx,9.5,-3+sz,1.1)], 2)
    return v

def build_elephant_cute():
    # 코끼리 v8 (지금 게임에 쓰는 것): 귀여운 버전 — 큰 네모 머리 + 낮은 몸통 + 짧은 다리(흰 발톱),
    # 머리 옆으로 크게 펼친 귀(앞면 분홍), 아래 2칸 + 바깥 위 1칸 남색 눈, 계단처럼 내려와 끝이 위로 말린 코 + 콧구멍,
    # 코 양옆 짧은 흰 상아, 엉덩이에서 내려온 꼬리(끝 진한색). 28×20×32, 좌우 대칭
    PAL.clear(); PAL.update({1: ("Gray", (0.60, 0.60, 0.62)), 2: ("Dark", (0.45, 0.45, 0.47)),
        3: ("EarPink", (0.95, 0.74, 0.74)), 4: ("White", (0.97, 0.97, 0.95)), 5: ("Navy", (0.08, 0.12, 0.22))})
    W, H, L = 28, 20, 32
    v = np.zeros((W, H, L), dtype=int)
    def mbox(x0,x1,y0,y1,z0,z1,c):
        for x in range(x0, x1+1): v[x, y0:y1+1, z0:z1+1] = c; v[W-1-x, y0:y1+1, z0:z1+1] = c
    def rounded(x0,x1,y0,y1,z0,z1,c):           # 모서리 깎은 상자
        for x in range(x0, x1+1):
            for y in range(y0, y1+1):
                for z in range(z0, z1+1):
                    if (x in (x0,x1)) + (y in (y0,y1)) + (z in (z0,z1)) < 2: v[x,y,z] = c
    o = 2
    for lz in (3, 17):                          # 다리 + 앞쪽 흰 발톱
        mbox(o+5,o+8,0,4,lz,lz+4,1); mbox(o+5,o+5,0,0,lz+4,lz+4,4); mbox(o+8,o+8,0,0,lz+4,lz+4,4)
    rounded(o+5,o+18,3,13,1,15,1)               # 몸통
    rounded(o+4,o+19,4,18,13,24,1)              # 큰 네모 머리
    mbox(0,6,6,17,16,18,1)                      # 귀
    for y in (6,17): mbox(0,0,y,y,16,18,0)
    mbox(0,1,6,6,16,18,0)
    mbox(1,5,8,15,18,18,3); mbox(1,1,8,8,18,18,1); mbox(1,1,15,15,18,18,1)
    mbox(o+6,o+8,11,12,24,24,5); mbox(o+6,o+7,13,13,24,24,5)          # 큰 눈 (3×2 + 바깥 위 2칸)
    for z, (y0, y1) in zip(range(25, 30), ((6,11),(4,9),(2,6),(1,4),(1,3))): mbox(o+10,o+11,y0,y1,z,z,1)   # 코
    mbox(o+10,o+11,1,6,30,31,1)                 # 위로 선 코끝
    mbox(o+10,o+10,1,1,28,28,0); mbox(o+10,o+10,1,1,31,31,0)
    mbox(o+11,o+11,6,6,30,31,0); mbox(o+11,o+11,5,5,30,31,2)          # 콧구멍
    mbox(o+8,o+9,6,6,25,27,4)                   # 상아
    mbox(o+11,o+11,8,11,0,0,1); mbox(o+11,o+11,6,7,0,0,2)             # 꼬리
    return v

def export_obj(v, name, scale):
    W,H,L = v.shape
    cx, cz = W/2, L/2
    verts, faces = [], {k:[] for k in PAL}
    normals = [(1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1)]
    # 각 면의 네 꼭짓점 (반시계, 바깥에서 볼 때)
    quads = {
     0:[(1,0,0),(1,1,0),(1,1,1),(1,0,1)],
     1:[(0,0,1),(0,1,1),(0,1,0),(0,0,0)],
     2:[(0,1,0),(0,1,1),(1,1,1),(1,1,0)],
     3:[(0,0,0),(1,0,0),(1,0,1),(0,0,1)],
     4:[(0,0,1),(1,0,1),(1,1,1),(0,1,1)],
     5:[(1,0,0),(0,0,0),(0,1,0),(1,1,0)],
    }
    def solid(x,y,z):
        return 0<=x<W and 0<=y<H and 0<=z<L and v[x,y,z]>0
    for x in range(W):
        for y in range(H):
            for z in range(L):
                c = v[x,y,z]
                if not c: continue
                for i,(nx,ny,nz) in enumerate(normals):
                    if solid(x+nx,y+ny,z+nz): continue
                    idx=[]
                    for (a,b,d) in quads[i]:
                        verts.append(((x+a-cx)*scale,(y+b)*scale,(z+d-cz)*scale))
                        idx.append(len(verts))
                    faces[c].append((idx,i+1))
    with open(f"{name}.obj","w") as f:
        f.write(f"mtllib {name}.mtl\no {name}\n")
        for p in verts: f.write("v %.4f %.4f %.4f\n"%p)
        for n in normals: f.write("vn %d %d %d\n"%n)
        for c,fl in faces.items():
            if not fl: continue
            f.write(f"usemtl {name}_{PAL[c][0]}\n")
            for idx,n in fl:
                f.write("f "+" ".join(f"{i}//{n}" for i in idx)+"\n")
    with open(f"{name}.mtl","w") as f:
        for c,(nm,col) in PAL.items():
            f.write(f"newmtl {name}_{nm}\nKa 0 0 0\nKd %.3f %.3f %.3f\nKs 0 0 0\nd 1\nillum 1\n\n"%col)
    return sum(len(x) for x in faces.values())

def preview(v, path):
    import matplotlib; matplotlib.use("Agg")
    import matplotlib.pyplot as plt
    W,H,L = v.shape
    filled = v>0
    colors = np.empty(v.shape, dtype=object)
    for k,(n,c) in PAL.items(): colors[v==k] = matplotlib.colors.to_hex(c)
    # matplotlib 축: (x, z, y)로 바꿔서 y를 위로
    f2 = np.transpose(filled,(0,2,1)); c2 = np.transpose(colors,(0,2,1))
    fig = plt.figure(figsize=(12,4))
    for i,(el,az) in enumerate([(20,60),(15,100),(25,200)]):
        ax = fig.add_subplot(1,3,i+1, projection='3d')
        ax.voxels(f2, facecolors=c2, edgecolor=(0,0,0,0.15))
        ax.set_box_aspect((W,L,H)); ax.view_init(el,az); ax.axis('off')
    plt.tight_layout(); plt.savefig(path, dpi=90)

if __name__=="__main__":
    import sys
    name = sys.argv[1] if len(sys.argv) > 1 else "Tiger"     # python voxel_model.py Penguin
    v = {"Tiger": build_tiger, "Penguin": build_penguin,
         "Chicken": build_chicken, "Bull": build_bull, "Owl": build_owl, "Mole": build_mole,
         "Giraffe": build_giraffe, "GiraffeNeck": build_giraffe_neck, "Whale": build_whale, "Cat": build_cat, "Elephant": build_elephant_cute}[name]()
    preview(v,"preview.png")
    print("faces", export_obj(v,name,0.055))
