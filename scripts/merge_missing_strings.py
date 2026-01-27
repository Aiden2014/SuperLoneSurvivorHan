#!/usr/bin/env python
# -*- coding: utf-8 -*-
"""
find lines in strings_missing.csv whose second column is not in the second column of strings.csv,
and add these lines to strings.csv.
"""

import csv
import os

def main():
    base_dir = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    strings_path = os.path.join(base_dir, "resources", "strings.csv")
    missing_path = os.path.join(base_dir, "resources", "strings_missing.csv")
    
    # Read the second column values from strings.csv
    existing_col2 = set()
    strings_rows = []
    
    with open(strings_path, 'r', encoding='utf-8', newline='') as f:
        reader = csv.reader(f)
        for row in reader:
            strings_rows.append(row)
            if len(row) >= 2:
                existing_col2.add(row[1])
    
    print(f"strings.csv has {len(strings_rows)} rows")
    print(f"strings.csv second column has {len(existing_col2)} unique values")
    
    # Read strings_missing.csv
    missing_rows = []
    with open(missing_path, 'r', encoding='utf-8', newline='') as f:
        reader = csv.reader(f)
        for row in reader:
            missing_rows.append(row)
    
    print(f"strings_missing.csv has {len(missing_rows)} rows")
    
    # Find rows whose second column is not in strings.csv (deduplicated)
    rows_to_add = []
    seen_col2 = set()  # For deduplication
    
    for row in missing_rows:
        if len(row) >= 2:
            col2_value = row[1]
            # If the second column is not in strings.csv and has not been added yet
            if col2_value not in existing_col2 and col2_value not in seen_col2:
                rows_to_add.append(row)
                seen_col2.add(col2_value)
    
    print(f"\nNumber of rows to add (deduplicated): {len(rows_to_add)}")
    
    if rows_to_add:
        print("\nRows to add:")
        for i, row in enumerate(rows_to_add[:10]):  # Show only the first 10 rows
            col2_preview = row[1][:50] + "..." if len(row[1]) > 50 else row[1]
            print(f"  {i+1}. {col2_preview}")
        if len(rows_to_add) > 10:
            print(f"  ... 还有 {len(rows_to_add) - 10} 行")
        
        # Add new rows to strings.csv
        with open(strings_path, 'a', encoding='utf-8', newline='') as f:
            writer = csv.writer(f)
            for row in rows_to_add:
                writer.writerow(row)
        
        print(f"\nAdded {len(rows_to_add)} rows to strings.csv")
    else:
        print("\nAll rows already exist in strings.csv, no need to add")

if __name__ == "__main__":
    main()
