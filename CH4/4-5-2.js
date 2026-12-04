async function azureRecognizeEntity() {
    const documents = [
        `
        萊恩：「在桃園的購物中心逛街」。
        伊安：「在高雄的辦公室裡寫程式」。
        柯克：「在台中的市區開車兜風」。
        `,
    ];

    const results = await client.recognizeEntities(documents, "zh");

    for (let idx = 0; idx < results.length; idx++) {
        const result = results[idx];
        if (!result.error) {
            console.log(documents[idx]);
            for (const entity of result.entities) {
                console.log(
                    `\t詞: ${entity.text}, 分類: ${entity.category}, 子分類: ${entity.subCategory || "N/A"}, 信心分數: ${entity.confidenceScore}`
                );
            }
        } else {
            console.log(`Error: ${result.error}`);
        }
    }
}

azureRecognizeEntity().catch(console.error);