#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
extend font image - multi-line layout
The first line retains the original game's English characters.
Starting from the second line, add 100 Chinese characters per line, each line 9 pixels high.
"""

from PIL import Image, ImageDraw, ImageFont
from pathlib import Path


def find_separator_positions(img):
    """
    Find the x-coordinates of all pink separators
    
    Args:
        img: PIL Image object
        
    Returns:
        list: List of x-coordinates of all pink pixels
    """
    width = img.width
    separators = []
    for x in range(width):
        pixel = img.getpixel((x, 0))
        if len(pixel) >= 3 and pixel[0] == 255 and pixel[1] == 0 and pixel[2] == 255:
            separators.append(x)
    return separators

def render_char_to_pixels(char, font, char_width=9, char_height=8):
    """
    Render a single character to a pixel image with outline effect.
    - Orthogonal directions (up, down, left, right): solid black (0, 0, 0, 255)
    - Diagonal directions (top-left, top-right, bottom-left, bottom-right): semi-transparent black (0, 0, 0, 128)
    - Main body: white (255, 255, 255, 255)
    """
    # 1. Render the original 7x7 character on a small canvas (white)
    # We use L mode (grayscale) for rendering to easily extract pixel data
    temp_font_img = Image.new('L', (char_width, char_height), 0)
    temp_draw = ImageDraw.Draw(temp_font_img)
    
    # The y offset here may need to be fine-tuned based on font to ensure the 7x7 character is centered in the 9x9 canvas
    # Normally, a 7x7 character centered in a 9x9 canvas should start at (1, 1)
    temp_draw.text((1, 0), char, font=font, fill=255)
    
    # 2. Create the final RGBA canvas
    out_img = Image.new('RGBA', (char_width, char_height), (0, 0, 0, 0))
    pixels = out_img.load()
    
    # Get the pixel distribution of the original font
    font_data = temp_font_img.load()
    
    # Define neighbor offsets
    # Orthogonal directions (up, down, left, right)
    ortho_neighbors = [(-1, 0), (1, 0), (0, -1), (0, 1)]
    # Diagonal directions (top-left, top-right, bottom-left, bottom-right)
    diag_neighbors = [(-1, -1), (1, -1), (-1, 1), (1, 1)]

    # 3. Draw in order of priority: first diagonal outline, then orthogonal outline, and finally the white main body
    # This ensures the overlapping parts have the correct color (orthogonal outline's solid black covers diagonal's semi-transparent black)

    # First pass: draw diagonal outline (semi-transparent black)
    for y in range(char_height):
        for x in range(char_width):
            if font_data[x, y] > 128:  # If the current point has text
                for dx, dy in diag_neighbors:
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < char_width and 0 <= ny < char_height:
                        # Only draw semi-transparent black where nothing has been drawn yet
                        if pixels[nx, ny][3] == 0: 
                            pixels[nx, ny] = (0, 0, 0, 169)

    # Second pass: draw orthogonal outline (solid black)
    for y in range(char_height):
        for x in range(char_width):
            if font_data[x, y] > 128:
                for dx, dy in ortho_neighbors:
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < char_width and 0 <= ny < char_height:
                        # Solid black covers the previous semi-transparent black
                        pixels[nx, ny] = (0, 0, 0, 255)

    # Third pass: draw the main body (white)
    for y in range(char_height):
        for x in range(char_width):
            if font_data[x, y] > 128:
                pixels[x, y] = (255, 255, 255, 255)

    return out_img


def extend_font_image(original_img_path, chinese_chars_file, font_path, output_path, 
                         chars_per_row=100, row_height=9):
    """
    Extend font image - multi-line layout
    
    Args:
        original_img_path: Original font image path
        chinese_chars_file: Chinese characters file path
        font_path: Font file path
        output_path: Output image path
        chars_per_row: Number of characters per row
        row_height: Row height (pixels)
    """
    print(f"Reading original image: {original_img_path}")
    original_img = Image.open(original_img_path)
    
    # Ensure the image is in RGBA mode
    if original_img.mode != 'RGBA':
        original_img = original_img.convert('RGBA')
    
    orig_width, orig_height = original_img.size
    print(f"Original image size: {orig_width}x{orig_height}")
    
    # Find separator positions in the original image
    separators = find_separator_positions(original_img)
    print(f"Found {len(separators)} character separators in the original image")
    
    print(f"Reading Chinese characters: {chinese_chars_file}")
    with open(chinese_chars_file, 'r', encoding='utf-8') as f:
        chinese_chars = f.read().strip()
    
    print(f"Need to add {len(chinese_chars)} Chinese characters")
    
    # Calculate how many rows are needed to place Chinese characters
    chinese_rows = (len(chinese_chars) + chars_per_row - 1) // chars_per_row
    print(f"Chinese characters will be divided into {chinese_rows} rows, with {chars_per_row} characters per row")
    
    # Load font
    print(f"Loading font: {font_path}")
    try:
        font = ImageFont.truetype(str(font_path), 8)
    except Exception as e:
        print(f"Error: Unable to load font: {e}")
        return
    
    # Calculate width per row: each character 8px + 1px separator = 9px per char
    # Add 1 pink separator at the end of each row
    char_width = 9
    separator_width = 1
    chars_width_per_row = chars_per_row * (char_width + separator_width) + separator_width
    
    # New image width is the max of original width and Chinese row width
    new_width = max(orig_width, chars_width_per_row)
    
    # New image height = original height + (number of Chinese rows * row height)
    new_height = orig_height + chinese_rows * row_height
    
    print(f"New image size: {new_width}x{new_height}")
    print(f"  - Row 1 (original English): height {orig_height}px")
    print(f"  - Rows 2-{chinese_rows+1} (Chinese): height {row_height}px each")
    
    # Create new image (transparent background)
    new_img = Image.new('RGBA', (new_width, new_height), (0, 0, 0, 0))
    
    # Paste original image to the first row
    new_img.paste(original_img, (0, 0))
    print("Copied original English character row")
    
    # Add Chinese characters starting from the second row
    current_y = orig_height
    char_index = 0
    
    for row_idx in range(chinese_rows):
        print(f"Processing row {row_idx + 2} (Chinese row {row_idx + 1})...")
        
        # Get the characters to render in this row
        row_chars = chinese_chars[char_index:char_index + chars_per_row]
        actual_chars = len(row_chars)
        
        current_x = 0
        
        # Draw each character in this row
        for i, char in enumerate(row_chars):
            # Add pink separator (entire column)
            for dy in range(row_height):
                if dy == 0:
                    # First row is pink separator
                    new_img.putpixel((current_x, current_y + dy), (255, 0, 255, 255))
                else:
                    # Other rows remain transparent
                    new_img.putpixel((current_x, current_y + dy), (0, 0, 0, 0))
            
            current_x += separator_width
            
            # Render character (height is row_height - 1 because the first row is separator)
            char_img = render_char_to_pixels(char, font, char_width, row_height - 1)
            
            # Paste character onto new image (starting from second row, offset by 1 pixel to the right)
            temp_layer = Image.new('RGBA', new_img.size, (0, 0, 0, 0))
            temp_layer.paste(char_img, (current_x, current_y + 1))
            new_img = Image.alpha_composite(new_img, temp_layer)
            
            current_x += char_width
        
        # Add pink separator at the end of this row
        for dy in range(row_height):
            if dy == 0:
                new_img.putpixel((current_x, current_y + dy), (255, 0, 255, 255))
            else:
                new_img.putpixel((current_x, current_y + dy), (0, 0, 0, 0))
        
        print(f"  - Added {actual_chars} characters")
        
        char_index += actual_chars
        current_y += row_height
    
    print(f"Total added {char_index} Chinese characters")
    print(f"Saving image: {output_path}")
    new_img.save(output_path, 'PNG')
    
    print("Done!")
    print(f"\nImage info:")
    print(f"  - Total size: {new_img.width}x{new_img.height}")
    print(f"  - Row 1: Original English characters ({orig_height}px height)")
    print(f"  - Rows 2-{chinese_rows+1}: Chinese characters, {chars_per_row} characters per row, {row_height}px height")


def main():
    # 设置文件路径
    project_root = Path(__file__).parent.parent
    
    original_img_path = project_root / 'resources' / 'font.png'
    chinese_chars_file = project_root / 'resources' / 'unique_chinese_chars.txt'
    font_path = project_root / 'resources' / 'fusion-pixel-8px-monospaced-zh_hans.ttf'
    output_path = project_root / 'resources' / 'font-extend.png'
    
    if not original_img_path.exists():
        print(f"Error: Original image not found {original_img_path}")
        return
    
    if not chinese_chars_file.exists():
        print(f"Error: Chinese characters file not found {chinese_chars_file}")
        return
    
    if not font_path.exists():
        print(f"Error: Font file not found {font_path}")
        return
    
    # Extend font image (multi-line layout)
    # 100 characters per row, 10 pixels height per row
    extend_font_image(
        original_img_path, 
        chinese_chars_file, 
        font_path, 
        output_path,
        chars_per_row=100,
        row_height=10
    )


if __name__ == '__main__':
    main()
